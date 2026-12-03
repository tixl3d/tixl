#nullable enable
using System.Globalization;
using System.IO;
using System.Text;
using T3.Graphics.Compat;
using T3.Core.DataTypes;
using T3.Core.Logging;
using T3.Core.Rendering;
using T3.Core.Resource;
using T3.Core.Resource.Assets;
using T3.Core.Utils;

namespace Lib.io.file;

[Guid("d2a3f0b4-8a17-4c22-9b61-2a4e6d81b0c5")]
internal sealed class WriteObj : Instance<WriteObj>, IStatusProvider
{
    [Output(Guid = "572dd7d6-1c5f-4490-8f72-e14a941eed69")]
    public readonly Slot<MeshBuffers> Data = new();

    [Output(Guid = "4C2E8F1B-9D74-4E89-A0B3-71C6F25AE9D1")]
    public readonly Slot<string> Result = new();

    [Output(Guid = "B7E9A2D4-1F63-4D8A-B5C0-9E8F27C64A31")]
    public readonly Slot<string> OutFilepath = new();

    public WriteObj()
    {
        Result.UpdateAction += Update;
        Data.UpdateAction += Update;
    }

    private void Update(EvaluationContext context)
    {
        var mesh = MeshBuffer.GetValue(context);
        var folder = Folder.GetValue(context) ?? string.Empty;
        var fileName = FileName.GetValue(context) ?? string.Empty;
        //var trigger = MathUtils.WasTriggered(TriggerWrite.GetValue(context), ref _triggerWrite);

        var relativePath = BuildRelativePath(folder, fileName);

        var meshChanged = !ReferenceEquals(mesh, _lastMeshBuffer);
        var pathChanged = relativePath != _lastPath;
        if (mesh == null) {
            return;
        }
        else
        {
            Data.Value = mesh;
        }
        if (MathUtils.WasTriggered(TriggerWrite.GetValue(context), ref _triggerWrite))
        {
            _lastMeshBuffer = mesh;
            _lastPath = relativePath;

            if (string.IsNullOrWhiteSpace(relativePath))
            {
                _statusMessage = "File name is empty";
                Log.Warning(_statusMessage, this);
                Result.Value = string.Empty;
            }
            else if (mesh?.VertexBuffer?.Buffer == null || mesh.IndicesBuffer?.Buffer == null)
            {
                _statusMessage = "No valid mesh buffer connected";
                Log.Error(_statusMessage, this);
                Result.Value = string.Empty;
            }
            else if (TryWrite(mesh, relativePath))
            {
                Result.Value = relativePath;
            }
            else
            {
                Result.Value = string.Empty;
            }
            TriggerWrite.SetTypedInputValue(false);
            _triggerWrite = false;
        }

        OutFilepath.Value = relativePath;
    }

    private static string BuildRelativePath(string folder, string fileName)
    {
        var name = SanitizeObjFileName(fileName);
        if (name.Length == 0)
            return string.Empty;

        var dir = folder.Trim();
        if (dir.Length == 0)
            return name;

        // Normalize slashes for the asset registry.
        dir = dir.Replace('\\', '/').TrimEnd('/');
        return $"{dir}/{name}";
    }

    /// <summary>
    /// Reduces the user-provided <see cref="FileName"/> to a single, safe file-name segment that always
    /// ends in ".obj": invalid characters and path separators are replaced (so a file name can neither
    /// break the write nor redirect it out of <see cref="Folder"/>), and an already given extension is
    /// replaced instead of appended ("mesh.ply" → "mesh.obj", "mesh" → "mesh.obj").
    /// </summary>
    private static string SanitizeObjFileName(string fileName)
    {
        const string objExtension = ".obj";

        var name = (fileName ?? string.Empty).Trim();

        // Keep it one segment: a stray separator must not escape the target folder.
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
            name = name.Replace(invalidChar, '_');

        // Windows silently drops trailing dots and spaces, which would swallow the extension.
        name = name.TrimEnd('.', ' ');

        if (name.Length == 0)
            return string.Empty;

        var lastDot = name.LastIndexOf('.');
        if (lastDot > 0)
            name = name[..lastDot];

        return name + objExtension;
    }

    private bool TryWrite(MeshBuffers mesh, string relativePath)
    {
        if (!AssetRegistry.TryResolveAddressForWriting(relativePath, this, out var absolutePath, out var failureReason))
        {
            _statusMessage = failureReason;
            Log.Error(failureReason, this);
            return false;
        }

        if (!TryReadBuffer(mesh.VertexBuffer, out PbrVertex[]? vertices) || vertices == null)
        {
            _statusMessage = "Failed to read vertex buffer from GPU";
            Log.Error(_statusMessage, this);
            return false;
        }

        if (!TryReadBuffer(mesh.IndicesBuffer, out Int3[]? indices) || indices == null)
        {
            _statusMessage = "Failed to read index buffer from GPU";
            Log.Error(_statusMessage, this);
            return false;
        }

        try
        {
            var directory = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            int writtenVertices;
            using (var writer = new StreamWriter(absolutePath, false, new UTF8Encoding(false)))
            {
                writtenVertices = WriteObjContent(writer, vertices, indices, mesh.PartRanges);
            }

            _statusMessage = $"Saved {writtenVertices} vertices / {indices.Length} faces → {relativePath}";
            Log.Info(_statusMessage, this);
            return true;
        }
        catch (Exception e)
        {
            _statusMessage = $"Failed to write OBJ file '{absolutePath}': {e.Message}";
            Log.Error(_statusMessage, this);
            return false;
        }
    }

    private static bool TryReadBuffer<T>(BufferWithViews? source, out T[]? data) where T : struct
    {
        data = null;
        if (source?.Buffer == null || source.Srv == null)
            return false;

        var elementCount = source.Srv.Description.Buffer.ElementCount;
        if (elementCount <= 0)
        {
            data = Array.Empty<T>();
            return true;
        }

        var device = ResourceManager.Device;
        var immediateContext = device.ImmediateContext;

        // Copied to a staging buffer: only those can be mapped for reading.
        var description = source.Buffer.Description;
        description.Usage = ResourceUsage.Staging;
        description.BindFlags = BindFlags.None;
        description.CpuAccessFlags = CpuAccessFlags.Read;
        description.OptionFlags = ResourceOptionFlags.None;

        using var stagingBuffer = new Buffer(device, description);
        immediateContext.CopyResource(source.Buffer, stagingBuffer);

        var dataBox = immediateContext.MapSubresource(stagingBuffer, 0, MapMode.Read, MapFlags.None);
        try
        {
            data = new T[elementCount];
            GraphicsUtilities.Read(dataBox.DataPointer, data, 0, elementCount);
            return true;
        }
        finally
        {
            immediateContext.UnmapSubresource(stagingBuffer, 0);
        }
    }

    private static int WriteObjContent(TextWriter writer, PbrVertex[] vertices, Int3[] indices,
                                       MeshChunkDef[]? partRanges)
    {
        var inv = CultureInfo.InvariantCulture;

        // Heuristic: only emit the extended "v x y z r g b" form if at least
        // one vertex carries non-default color. Keeps files clean when there
        // is no color data, and Blender-friendly when there is.
        var includeColors = false;
        for (var i = 0; i < vertices.Length; i++)
        {
            if (vertices[i].ColorRgb != Vector3.One)
            {
                includeColors = true;
                break;
            }
        }

        var hasParts = CoversAllFaces(partRanges, indices.Length);
        writer.WriteLine("# Exported by Tixl3d");
        writer.WriteLine($"# Vertices: {vertices.Length} corners, Faces: {indices.Length}"
                         + (includeColors ? " (with vertex colors)" : string.Empty)
                         + (hasParts && partRanges!.Length > 1 ? $", Parts: {partRanges.Length}" : string.Empty));
        writer.WriteLine();

        if (!hasParts)
        {
            for (var i = 0; i < vertices.Length; i++)
                WriteVertex(writer, vertices[i], includeColors, inv);

            WriteTexcoordsAndNormals(writer, vertices, inv);

            for (var i = 0; i < indices.Length; i++)
            {
                var f = indices[i];
                writer.Write("f ");
                WriteFaceVertex(writer, f.X + 1);
                writer.Write(' ');
                WriteFaceVertex(writer, f.Y + 1);
                writer.Write(' ');
                WriteFaceVertex(writer, f.Z + 1);
                writer.WriteLine();
            }

            return vertices.Length;
        }

        // Weld identical corners into shared positions, part by part: a mesh compiled one vertex per face corner
        // otherwise imports into Blender as a cloud of separate triangles. Positions are only shared within a part,
        // so separate parts stay separate objects.
        var positionOfVertex = new int[vertices.Length];
        var positionCount = 0;
        for (var partIndex = 0; partIndex < partRanges!.Length; partIndex++)
        {
            var part = partRanges[partIndex];
            var firstFace = Math.Clamp(part.StartFaceIndex, 0, indices.Length);
            var faceEnd = Math.Clamp(firstFace + part.FaceCount, firstFace, indices.Length);
            var positions = new Dictionary<PositionKey, int>();
            for (var faceIndex = firstFace; faceIndex < faceEnd; faceIndex++)
            {
                var face = indices[faceIndex];
                for (var corner = 0; corner < 3; corner++)
                {
                    var vertexIndex = corner == 0 ? face.X : corner == 1 ? face.Y : face.Z;
                    if (positionOfVertex[vertexIndex] != 0)
                        continue;

                    var vertex = vertices[vertexIndex];
                    var key = new PositionKey(vertex.Position, includeColors ? vertex.ColorRgb : Vector3.One);
                    if (!positions.TryGetValue(key, out var position))
                    {
                        position = ++positionCount;
                        positions.Add(key, position);
                        WriteVertex(writer, vertex, includeColors, inv);
                    }

                    positionOfVertex[vertexIndex] = position;
                }
            }
        }

        WriteTexcoordsAndNormals(writer, vertices, inv);

        // Objects and groups per part, so Blender can keep or split them by object or group.
        var wroteObject = false;
        for (var partIndex = 0; partIndex < partRanges!.Length; partIndex++)
        {
            var part = partRanges[partIndex];
            if (part.FaceCount == 0)
                continue;

            if (wroteObject)
                writer.WriteLine();

            wroteObject = true;
            var name = "part_" + partIndex.ToString("D3", inv);
            writer.WriteLine("o " + name);
            writer.WriteLine("g " + name);

            var firstFace = Math.Clamp(part.StartFaceIndex, 0, indices.Length);
            var faceEnd = Math.Clamp(firstFace + part.FaceCount, firstFace, indices.Length);
            for (var faceIndex = firstFace; faceIndex < faceEnd; faceIndex++)
            {
                var face = indices[faceIndex];
                writer.Write("f ");
                WriteFaceVertex(writer, positionOfVertex[face.X], face.X + 1);
                writer.Write(' ');
                WriteFaceVertex(writer, positionOfVertex[face.Y], face.Y + 1);
                writer.Write(' ');
                WriteFaceVertex(writer, positionOfVertex[face.Z], face.Z + 1);
                writer.WriteLine();
            }
        }

        return positionCount;
    }

    /** True when the ranges are valid and between them cover every face of the mesh exactly once. */
    private static bool CoversAllFaces(MeshChunkDef[]? ranges, int faceCount)
    {
        if (ranges == null || ranges.Length == 0)
            return false;

        // The ranges have to cover the faces in order, without a gap or overlap: a producer that only
        // copied or clamped the table must not put faces into the wrong object.
        var expectedStart = 0;
        foreach (var range in ranges)
        {
            if (range.StartFaceIndex != expectedStart || range.FaceCount < 0)
                return false;

            expectedStart += range.FaceCount;
        }

        return expectedStart == faceCount;
    }

    private static void WriteVertex(TextWriter writer, PbrVertex vertex, bool includeColors, CultureInfo inv)
    {
        var p = vertex.Position;
        writer.Write("v ");
        writer.Write(p.X.ToString("R", inv)); writer.Write(' ');
        writer.Write(p.Y.ToString("R", inv)); writer.Write(' ');
        writer.Write(p.Z.ToString("R", inv));

        if (includeColors)
        {
            var c = vertex.ColorRgb;
            writer.Write(' ');
            writer.Write(c.X.ToString("R", inv)); writer.Write(' ');
            writer.Write(c.Y.ToString("R", inv)); writer.Write(' ');
            writer.Write(c.Z.ToString("R", inv));
        }

        writer.WriteLine();
    }

    private static void WriteTexcoordsAndNormals(TextWriter writer, PbrVertex[] vertices, CultureInfo inv)
    {
        for (var i = 0; i < vertices.Length; i++)
        {
            var uv = vertices[i].Texcoord;
            writer.Write("vt ");
            writer.Write(uv.X.ToString("R", inv)); writer.Write(' ');
            writer.WriteLine(uv.Y.ToString("R", inv));
        }

        for (var i = 0; i < vertices.Length; i++)
        {
            var n = vertices[i].Normal;
            writer.Write("vn ");
            writer.Write(n.X.ToString("R", inv)); writer.Write(' ');
            writer.Write(n.Y.ToString("R", inv)); writer.Write(' ');
            writer.WriteLine(n.Z.ToString("R", inv));
        }

        writer.WriteLine();
    }

    private static void WriteFaceVertex(TextWriter writer, int positionIndex, int attributeIndex)
    {
        writer.Write(positionIndex);
        writer.Write('/');
        writer.Write(attributeIndex);
        writer.Write('/');
        writer.Write(attributeIndex);
    }

    private static void WriteFaceVertex(TextWriter writer, int index)
    {
        WriteFaceVertex(writer, index, index);
    }

    private readonly record struct PositionKey(Vector3 Position, Vector3 Color);

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(_statusMessage) || _statusMessage.StartsWith("Saved ")
                   ? IStatusProvider.StatusLevel.Success
                   : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _statusMessage;

    private string _statusMessage = string.Empty;
    private bool _triggerWrite;
    private MeshBuffers? _lastMeshBuffer;
    private string? _lastPath;

    [Input(Guid = "6E1F2D9A-3C87-4B15-9E24-5A0B8D7F1C63")]
    public readonly InputSlot<MeshBuffers?> MeshBuffer = new();

    [Input(Guid = "8F4B7E2C-1A6D-4E93-B0C5-2D9A3F17E8B4")]
    public readonly InputSlot<string> Folder = new();

    [Input(Guid = "1C7A6E9F-4B85-4D23-8A07-3E9D5F2B1C64")]
    public readonly InputSlot<string> FileName = new();

    [Input(Guid = "3A9D5C1E-7B42-4F86-A1E9-6C0D2F83A5B7")]
    public readonly InputSlot<bool> TriggerWrite = new();
}