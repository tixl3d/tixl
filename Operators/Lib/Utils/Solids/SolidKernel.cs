#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using ManifoldSharp;

namespace Lib.Utils.Solids;

internal enum SolidOperations
{
    Union,
    Subtract,
    Intersect,
}

/// <summary>
/// Computes booleans of closed triangle meshes. The only place that knows the library doing the work, so it can be
/// replaced.
/// </summary>
internal static class SolidKernel
{
    /// <param name="inputs">The solids of each input. Those of the same input may overlap and are merged first.</param>
    /// <param name="operation">Combines the first input with all others.</param>
    /// <param name="reportProgress">Called with 0..1.</param>
    /// <returns>Positions are shared between triangles, so the mesh is closed by its indices.</returns>
    /// <exception cref="InvalidOperationException">The library rejected a mesh or failed.</exception>
    public static SolidMesh Compute(IReadOnlyList<List<SolidMesh>> inputs, SolidOperations operation, Action<float> reportProgress, CancellationToken token)
    {
        var solidCount = 0;
        foreach (var input in inputs)
            solidCount += input.Count;

        var progress = new Progress(reportProgress, solidCount, token);
        Manifold result;
        switch (operation)
        {
            case SolidOperations.Subtract:
            {
                result = Union(inputs[0], progress);
                var others = Union(CollectOthers(inputs), progress);
                if (!result.IsEmpty() && !others.IsEmpty())
                    result = Check(result.Difference(others));

                break;
            }
            case SolidOperations.Intersect:
            {
                result = Union(inputs[0], progress);
                for (var index = 1; index < inputs.Count && !result.IsEmpty(); index++)
                    result = Check(result.Intersection(Union(inputs[index], progress)));

                break;
            }
            default:
            {
                var all = CollectOthers(inputs);
                all.AddRange(inputs[0]);
                result = Union(all, progress);
                break;
            }
        }

        token.ThrowIfCancellationRequested();
        return Export(result);
    }

    private static List<SolidMesh> CollectOthers(IReadOnlyList<List<SolidMesh>> inputs)
    {
        var others = new List<SolidMesh>();
        for (var index = 1; index < inputs.Count; index++)
            others.AddRange(inputs[index]);

        return others;
    }

    /// <summary>
    /// Merges neighbors in pairs. This is many times faster than the batch operation of the library, which compares
    /// every solid with a growing result.
    /// </summary>
    private static Manifold Union(List<SolidMesh> solids, Progress progress)
    {
        if (solids.Count == 0)
            return Manifold.Empty();

        var current = new Manifold[solids.Count];
        var order = GetSpatialOrder(solids);
        Run(current.Length, index => current[index] = Import(solids[order[index]]), progress.Token);
        while (current.Length > 1)
        {
            var previous = current;
            var next = new Manifold[(previous.Length + 1) / 2];
            Run(next.Length, index =>
                             {
                                 if (2 * index + 1 == previous.Length)
                                 {
                                     next[index] = previous[2 * index];
                                     return;
                                 }

                                 next[index] = Check(previous[2 * index].Union(previous[2 * index + 1]));
                                 progress.AddMerge();
                             }, progress.Token);
            current = next;
        }

        return current[0];
    }

    private static void Run(int count, Action<int> action, CancellationToken token)
    {
        if (count < MinCountForThreads)
        {
            for (var index = 0; index < count; index++)
            {
                token.ThrowIfCancellationRequested();
                action(index);
            }

            return;
        }

        try
        {
            // Half of the cores, because rendering goes on meanwhile
            var options = new ParallelOptions { CancellationToken = token, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
            Parallel.For(0, count, options, action);
        }
        catch (AggregateException exception) when (exception.InnerException != null)
        {
            throw exception.InnerException;
        }
    }

    /** Along a curve that fills the space, so solids next to each other in the list are mostly close to each other. */
    private static int[] GetSpatialOrder(List<SolidMesh> solids)
    {
        var centers = new Vector3[solids.Count];
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (var index = 0; index < solids.Count; index++)
        {
            var sum = Vector3.Zero;
            foreach (var position in solids[index].Positions)
                sum += position;

            centers[index] = sum / solids[index].Positions.Count;
            min = Vector3.Min(min, centers[index]);
            max = Vector3.Max(max, centers[index]);
        }

        var size = max - min;
        var scale = (1 << CellBits) - 1;
        var keys = new long[solids.Count];
        var order = new int[solids.Count];
        for (var index = 0; index < solids.Count; index++)
        {
            var offset = centers[index] - min;
            var x = size.X > 0 ? (int)(offset.X / size.X * scale) : 0;
            var y = size.Y > 0 ? (int)(offset.Y / size.Y * scale) : 0;
            var z = size.Z > 0 ? (int)(offset.Z / size.Z * scale) : 0;
            var key = 0L;
            for (var bit = CellBits - 1; bit >= 0; bit--)
                key = key << 3 | (long)((x >> bit & 1) << 2 | (y >> bit & 1) << 1 | z >> bit & 1);

            keys[index] = key;
            order[index] = index;
        }

        Array.Sort(keys, order);
        return order;
    }

    private static Manifold Import(SolidMesh solid)
    {
        var mesh = new MeshGL { NumProp = 3 };
        mesh.VertProperties.Capacity = solid.Positions.Count * 3;
        foreach (var position in solid.Positions)
        {
            mesh.VertProperties.Add(position.X);
            mesh.VertProperties.Add(position.Y);
            mesh.VertProperties.Add(position.Z);
        }

        mesh.TriVerts.Capacity = solid.Triangles.Count;
        foreach (var index in solid.Triangles)
            mesh.TriVerts.Add((uint)index);

        mesh.FaceId.Capacity = solid.Faces.Count;
        foreach (var face in solid.Faces)
            mesh.FaceId.Add((uint)face);

        mesh.RunOriginalId.Add(Manifold.ReserveIds(1));
        mesh.RunIndex.Add(0);
        mesh.RunIndex.Add((uint)mesh.TriVerts.Count);
        return Check(Manifold.FromMeshGL(mesh));
    }

    private static Manifold Check(Manifold manifold)
    {
        // Also makes the library compute now rather than later on another thread
        var status = manifold.Status();
        if (status != Error.NoError)
            throw new InvalidOperationException(status.ToString());

        return manifold;
    }

    private static SolidMesh Export(Manifold manifold)
    {
        var mesh = manifold.GetMeshGL(0);
        var vertexCount = mesh.NumVert();
        var stride = (int)mesh.NumProp;

        // Solids next to each other in the export have their own copies of shared vertices
        var targets = new int[vertexCount];
        Array.Fill(targets, -1);
        for (var index = 0; index < mesh.MergeFromVert.Count; index++)
            targets[(int)mesh.MergeFromVert[index]] = (int)mesh.MergeToVert[index];

        var result = new SolidMesh();
        var indices = new int[vertexCount];
        for (var vertex = 0; vertex < vertexCount; vertex++)
        {
            if (targets[vertex] >= 0)
                continue;

            indices[vertex] = result.Positions.Count;
            result.Positions.Add(new Vector3(mesh.VertProperties[vertex * stride], mesh.VertProperties[vertex * stride + 1],
                                             mesh.VertProperties[vertex * stride + 2]));
        }

        for (var vertex = 0; vertex < vertexCount; vertex++)
        {
            if (targets[vertex] < 0)
                continue;

            var target = targets[vertex];
            while (targets[target] >= 0)
                target = targets[target];

            indices[vertex] = indices[target];
        }

        for (var triangle = 0; triangle < mesh.NumTri(); triangle++)
        {
            var a = indices[(int)mesh.TriVerts[triangle * 3]];
            var b = indices[(int)mesh.TriVerts[triangle * 3 + 1]];
            var c = indices[(int)mesh.TriVerts[triangle * 3 + 2]];
            if (a != b && b != c && c != a)
                result.AddTriangle(a, b, c, (int)mesh.FaceId[triangle]);
        }

        return result;
    }

    /** The merges of all inputs, which are most of the work. */
    private sealed class Progress(Action<float> report, int mergeCount, CancellationToken token)
    {
        public CancellationToken Token => token;

        public void AddMerge() => report(Interlocked.Increment(ref _count) / (float)mergeCount);

        private int _count;
    }

    private const int MinCountForThreads = 16;
    private const int CellBits = 10;
}
