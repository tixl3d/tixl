#nullable enable
using Lib.Utils;
using T3.Core.Rendering;

namespace Lib.geometry.convert;

/// <summary>
/// Compiles geometry parts into one mesh buffer with a chunk per part, plus the
/// pivot points and chunk indices that [DrawMeshChunks] needs. Vertices are
/// stored relative to their part's pivot, so moving, rotating or scaling a pivot
/// point transforms the whole chunk on the GPU.
/// </summary>
[Guid("c7e3a9f1-5d28-4b64-8a0f-2e9c6b1d7f35")]
[ExportDependencies("CDT.Core.dll")]
internal sealed class GeometryToMeshChunks : Instance<GeometryToMeshChunks>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "3a8f1c5e-b2d7-4e90-9c46-d1f5a7e3b082")]
    public readonly Slot<MeshBuffers?> Buffers = new();

    [Output(Guid = "e6b2d4a8-1f73-4c05-8e9b-a4c7f2d9e516")]
    public readonly Slot<StructuredList?> Points = new();

    [Output(Guid = "9d4c7f2a-6e18-4b53-a7c0-f3e8b5d1a294")]
    public readonly Slot<BufferWithViews?> GPoints = new();

    [Output(Guid = "52f8e1b7-c3a9-4d26-b0e4-7a1d9c6f3e58")]
    public readonly Slot<BufferWithViews?> ChunkIndices = new();

    [Output(Guid = "b1e7c4d3-8a52-4f09-9d6e-c2f5a8b7e143")]
    public readonly Slot<int> ChunkCount = new();

    public GeometryToMeshChunks()
    {
        Buffers.UpdateAction = Update;
        Points.UpdateAction = Update;
        GPoints.UpdateAction = Update;
        ChunkIndices.UpdateAction = Update;
        ChunkCount.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var geometry = Geometry.GetValue(context);
        _lastGeometry = geometry;
        var f1Source = PartField.Parse(SetF1To.GetValue(context));
        var f2Source = PartField.Parse(SetF2To.GetValue(context));
        _missingAttributeName = null;

        if (geometry == null || geometry.PrimitiveCount == 0)
        {
            Buffers.Value = null;
            Points.Value = null;
            GPoints.Value = null;
            ChunkIndices.Value = null;
            ChunkCount.Value = 0;
            return;
        }

        var writeSizeToScale = WriteSizeToScale.GetValue(context);
        _compiler.Compile(geometry, relativeToPartPivots: true);

        // Only curves, or polygons with fewer than 3 vertices: nothing to draw, and GPU buffers can't be empty
        if (_compiler.Vertices.Length == 0 || _compiler.Triangles.Length == 0)
        {
            Buffers.Value = null;
            Points.Value = null;
            GPoints.Value = null;
            ChunkIndices.Value = null;
            ChunkCount.Value = 0;
            return;
        }

        var chunks = _compiler.Chunks;
        var parts = geometry.Parts;

        _f1.Resolve(geometry, f1Source, chunks.Length);
        _f2.Resolve(geometry, f2Source, chunks.Length);
        _missingAttributeName = _f1.IsMissing ? f1Source.AttributeName : _f2.IsMissing ? f2Source.AttributeName : null;

        if (_pointList.NumElements != chunks.Length)
            _pointList.SetLength(chunks.Length);
        if (_chunkIndices.Length != chunks.Length)
            _chunkIndices = new int[chunks.Length];
        if (_chunkAttributes.Length != chunks.Length)
            _chunkAttributes = new MeshChunkAttributes[chunks.Length];

        for (var chunkIndex = 0; chunkIndex < chunks.Length; chunkIndex++)
        {
            // Part-less geometry is a single chunk anchored at the origin, so it renders where it was
            var pivot = parts.Length > 0 ? parts[chunkIndex].Pivot : Vector3.Zero;
            var seedIndex = parts.Length > 0 ? parts[chunkIndex].SeedIndex : 0;
            var boundingRadius = BoundingRadius(chunks[chunkIndex]);
            var scale = writeSizeToScale ? new Vector3(boundingRadius) : Vector3.One;
            var f1 = _f1.GetValue(1, chunkIndex, chunks.Length, seedIndex, boundingRadius);
            var f2 = _f2.GetValue(seedIndex, chunkIndex, chunks.Length, seedIndex, boundingRadius);
            _pointList.TypedElements[chunkIndex] = new Point
                                                       {
                                                           Position = pivot,
                                                           F1 = f1,
                                                           F2 = f2,
                                                           Orientation = Quaternion.Identity,
                                                           Scale = scale,
                                                           Color = Vector4.One,
                                                       };
            _chunkIndices[chunkIndex] = chunkIndex;
            _chunkAttributes[chunkIndex] = MeshChunkAttributes.Default with
                                               {
                                                   Pivot = pivot,
                                                   BoundingRadius = boundingRadius,
                                                   SeedIndex = seedIndex,
                                                   F1 = f1,
                                                   F2 = f2,
                                               };
        }

        ResourceManager.SetupBufferWithViews(_compiler.Vertices, ref _vertexBuffer);
        ResourceManager.SetupBufferWithViews(_compiler.Triangles, ref _indexBuffer);
        ResourceManager.SetupBufferWithViews(chunks, ref _chunkDefsBuffer);
        ResourceManager.SetupBufferWithViews(_chunkAttributes, ref _chunkAttributesBuffer);
        ResourceManager.SetupBufferWithViews(_pointList.TypedElements, ref _pointsBuffer);
        ResourceManager.SetupBufferWithViews(_chunkIndices, ref _chunkIndicesBuffer);

        _meshBuffers.VertexBuffer = _vertexBuffer!;
        _meshBuffers.IndicesBuffer = _indexBuffer!;
        _meshBuffers.ChunkDefsBuffer = _chunkDefsBuffer!;
        _meshBuffers.ChunkAttributesBuffer = _chunkAttributesBuffer;

        Buffers.Value = _meshBuffers;
        Points.Value = _pointList;
        GPoints.Value = _pointsBuffer;
        ChunkIndices.Value = _chunkIndicesBuffer;
        ChunkCount.Value = chunks.Length;
    }

    /** Distance of the chunk's farthest vertex from its pivot; vertices are stored relative to the pivot. */
    private float BoundingRadius(MeshChunkDef chunk)
    {
        var vertices = _compiler.Vertices;
        var end = Math.Min(chunk.StartVertexIndex + chunk.VertexCount, vertices.Length);
        var maxLengthSquared = 0f;
        for (var vertexIndex = chunk.StartVertexIndex; vertexIndex < end; vertexIndex++)
        {
            maxLengthSquared = MathF.Max(maxLengthSquared, vertices[vertexIndex].Position.LengthSquared());
        }

        return MathF.Sqrt(maxLengthSquared);
    }

    public IStatusProvider.StatusLevel GetStatusLevel() => _missingAttributeName == null ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;

    public string GetStatusMessage() => _missingAttributeName == null ? string.Empty : $"No float or int attribute '{_missingAttributeName}'; its field keeps the default.";

    #region ICustomDropdownHolder - keywords and the float and int attributes of the last input
    string ICustomDropdownHolder.GetValueForInput(Guid inputId) => PartField.GetDisplayValue(inputId == SetF1To.Input.InputDefinition.Id ? SetF1To.GetCurrentValue() : SetF2To.GetCurrentValue());

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId) => PartField.GetOptions(_lastGeometry);

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string? selected, bool isAListItem)
    {
        if (selected == null)
            return;

        if (inputId == SetF1To.Input.InputDefinition.Id)
        {
            SetF1To.SetTypedInputValue(PartField.ToStoredValue(selected));
        }
        else if (inputId == SetF2To.Input.InputDefinition.Id)
        {
            SetF2To.SetTypedInputValue(PartField.ToStoredValue(selected));
        }
    }
    #endregion

    /// <summary>
    /// What F1 or F2 of a chunk's point gets: a keyword, or a float or int attribute reduced to one value per part.
    /// Stored as text like the Set F1 To inputs of [CurvesToCPoints]: empty for Default, a bracketed keyword, or
    /// the attribute name.
    /// </summary>
    private sealed class PartField
    {
        public enum Sources
        {
            Default,
            Index,
            NormalizedIndex,
            SeedIndex,
            Size,
            Attribute,
        }

        public readonly record struct Source(Sources Kind, string AttributeName);

        public bool IsMissing { get; private set; }

        public static Source Parse(string? value)
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (trimmed.Length == 0)
                return default;

            for (var index = 0; index < KeywordLabels.Length; index++)
            {
                if (string.Equals(trimmed, KeywordLabels[index], StringComparison.OrdinalIgnoreCase))
                    return new Source((Sources)index, string.Empty);
            }

            return new Source(Sources.Attribute, trimmed);
        }

        public static string GetDisplayValue(string? value) => string.IsNullOrWhiteSpace(value) ? KeywordLabels[0] : value;

        public static string ToStoredValue(string selected)
        {
            var trimmed = selected.Trim();
            return string.Equals(trimmed, KeywordLabels[0], StringComparison.OrdinalIgnoreCase) ? string.Empty : trimmed;
        }

        /// <summary>The keywords, then the distinct float and int attribute names of the geometry.</summary>
        public static IEnumerable<string> GetOptions(Geometry? geometry)
        {
            foreach (var label in KeywordLabels)
                yield return label;

            if (geometry == null)
                yield break;

            var attributes = geometry.Attributes;
            for (var index = 0; index < attributes.Count; index++)
            {
                var attribute = attributes[index];
                if (!IsScalar(attribute) || IsScalarNameListedBefore(attributes, index, attribute.Name))
                    continue;

                yield return attribute.Name;
            }
        }

        /// <summary>
        /// Prepares the values for one geometry. Part values are used as they are; primitive, point and vertex values
        /// are averaged over the part's primitives, so a fragment gets e.g. the mean of its points.
        /// </summary>
        public void Resolve(Geometry geometry, Source source, int chunkCount)
        {
            _kind = source.Kind;
            IsMissing = false;
            if (_kind != Sources.Attribute)
                return;

            if (_partValues.Length != chunkCount)
                _partValues = new float[chunkCount];

            foreach (var domain in LookupOrder)
            {
                if (!TryGetFloats(geometry, source.AttributeName, domain, out var values))
                    continue;

                for (var chunkIndex = 0; chunkIndex < chunkCount; chunkIndex++)
                {
                    _partValues[chunkIndex] = domain == AttributeDomain.Part
                                                  ? Get(values, chunkIndex)
                                                  : AverageOverPart(geometry, domain, values, chunkIndex);
                }

                return;
            }

            IsMissing = true;
        }

        public float GetValue(float defaultValue, int chunkIndex, int chunkCount, int seedIndex, float size)
        {
            switch (_kind)
            {
                case Sources.Index:
                    return chunkIndex;
                case Sources.NormalizedIndex:
                    return chunkCount > 1 ? chunkIndex / (float)(chunkCount - 1) : 0;
                case Sources.SeedIndex:
                    return seedIndex;
                case Sources.Size:
                    return size;
                case Sources.Attribute when !IsMissing:
                    return _partValues[chunkIndex];
                default:
                    return defaultValue;
            }
        }

        /** The mean over the primitives of a part, or of all primitives for part-less geometry (a single chunk). */
        private static float AverageOverPart(Geometry geometry, AttributeDomain domain, float[] values, int partIndex)
        {
            var parts = geometry.Parts;
            var primitiveStart = parts.Length > 0 ? parts[partIndex].PrimitiveStart : 0;
            var primitiveEnd = parts.Length > 0 ? primitiveStart + parts[partIndex].PrimitiveCount : geometry.PrimitiveCount;

            var sum = 0.0;
            var count = 0;
            for (var primitive = primitiveStart; primitive < primitiveEnd; primitive++)
            {
                if (domain == AttributeDomain.Primitive)
                {
                    sum += Get(values, primitive);
                    count++;
                    continue;
                }

                var vertexEnd = geometry.PrimitiveVertexOffsets[primitive + 1];
                for (var vertex = geometry.PrimitiveVertexOffsets[primitive]; vertex < vertexEnd; vertex++)
                {
                    sum += Get(values, domain == AttributeDomain.Point ? geometry.VertexPoints[vertex] : vertex);
                    count++;
                }
            }

            return count > 0 ? (float)(sum / count) : 0;
        }

        private bool TryGetFloats(Geometry geometry, string name, AttributeDomain domain, out float[] values)
        {
            if (geometry.Attributes.TryGet<float>(name, domain, out var floats))
            {
                values = floats.Values;
                return true;
            }

            if (!geometry.Attributes.TryGet<int>(name, domain, out var ints))
            {
                values = [];
                return false;
            }

            if (_converted.Length != ints.Values.Length)
                _converted = new float[ints.Values.Length];

            for (var index = 0; index < _converted.Length; index++)
                _converted[index] = ints.Values[index];

            values = _converted;
            return true;
        }

        private static float Get(float[] values, int index) => (uint)index < (uint)values.Length ? values[index] : 0;

        private static bool IsScalar(GeometryAttribute attribute) => attribute is GeometryAttribute<float> or GeometryAttribute<int>;

        private static bool IsScalarNameListedBefore(GeometryAttributes attributes, int end, string name)
        {
            for (var index = 0; index < end; index++)
            {
                if (IsScalar(attributes[index]) && string.Equals(attributes[index].Name, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /** Indexed by <see cref="Sources"/>, without Attribute. */
        private static readonly string[] KeywordLabels = ["<Default>", "<Index>", "<NormalizedIndex>", "<SeedIndex>", "<Size>"];

        /** Part values first: they describe a fragment directly, the other domains need averaging. */
        private static readonly AttributeDomain[] LookupOrder = [AttributeDomain.Part, AttributeDomain.Primitive, AttributeDomain.Point, AttributeDomain.Vertex];

        private Sources _kind;
        private float[] _partValues = [];
        private float[] _converted = [];
    }

    private readonly GeometryMeshCompiler _compiler = new();
    private readonly StructuredList<Point> _pointList = new(1);
    private readonly PartField _f1 = new();
    private readonly PartField _f2 = new();
    private Geometry? _lastGeometry;
    private string? _missingAttributeName;
    private int[] _chunkIndices = [];
    private MeshChunkAttributes[] _chunkAttributes = [];
    private BufferWithViews? _vertexBuffer;
    private BufferWithViews? _indexBuffer;
    private BufferWithViews? _chunkDefsBuffer;
    private BufferWithViews? _chunkAttributesBuffer;
    private BufferWithViews? _pointsBuffer;
    private BufferWithViews? _chunkIndicesBuffer;
    private readonly MeshBuffers _meshBuffers = new();

    [Input(Guid = "7f2c9e4b-d631-4a85-b9e7-0c5d8a3f1b62")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "49f97c2e-bcde-4fcc-97e1-edfe9af443de")]
    public readonly InputSlot<bool> WriteSizeToScale = new();

    [Input(Guid = "5ea95b16-cd95-49f2-a92f-d0fe901daaf7")]
    public readonly InputSlot<string> SetF1To = new();

    [Input(Guid = "19c643ba-910d-41a9-beb6-50d58d57e993")]
    public readonly InputSlot<string> SetF2To = new();
}
