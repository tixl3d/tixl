using System.Buffers.Binary;

namespace T3.Graphics.Compat;

public readonly record struct TriangleSubmissionCounts(long Total, long Candidates, long Rendered);

/// <summary>Samples one complete frame on demand. Snapshot indirect arguments before later draws overwrite them.</summary>
internal sealed class TriangleCountSample(IGraphicsBackend backend)
{
    private readonly record struct Batch(GpuBuffer Buffer, Topology Topology, int Count, int Stride, int? SourceTriangles, int? BaselineTriangles);
    private readonly List<Batch> _pending = new();
    private bool _requested, _collecting;
    private long _nextSampleTime, _baselineAdjustment, _candidates, _rendered;
    private TriangleSubmissionCounts? _completed;

    internal TriangleSubmissionCounts? Request()
    {
        _requested = true;
        return _completed;
    }

    internal bool BeginFrame()
    {
        if (_collecting && TryComplete())
        {
            _completed = new TriangleSubmissionCounts(_candidates + _baselineAdjustment, _candidates, _rendered);
            _collecting = false;
        }

        var requested = _requested;
        _requested = false;
        if (!requested || _collecting || Environment.TickCount64 < _nextSampleTime)
            return false;

        _nextSampleTime = Environment.TickCount64 + 200;
        _baselineAdjustment = _candidates = _rendered = 0;
        _collecting = true;
        return true;
    }

    internal void Add(Topology topology, long vertices, long instances)
    {
        var triangles = topology switch
                        {
                            Topology.TriangleList => vertices / 3,
                            Topology.TriangleStrip => Math.Max(0, vertices - 2),
                            _ => 0
                        };
        // A zero-instance indirect command still describes one candidate mesh range.
        _candidates += triangles * Math.Max(1, instances);
        _rendered += triangles * instances;
    }

    internal void CopyArguments(ICommandList commands, Topology topology, GpuBuffer arguments, int offset, int count, int stride, int? sourceTriangles, int? baselineTriangles)
    {
        // Both indirect formats start with a vertex/index count and an instance count.
        var size = checked((count - 1) * stride + 8);
        var staging = backend.CreateBuffer(new GpuBufferDescription
                                           {
                                               SizeInBytes = size,
                                               Memory = MemoryKind.Readback,
                                               Usage = BufferUsage.CopyDestination
                                           }, [], "Triangle profiler");
        commands.CopyBuffer(arguments, offset, staging, 0, size);
        _pending.Add(new Batch(staging, topology, count, stride, sourceTriangles, baselineTriangles));
    }

    private unsafe bool TryComplete()
    {
        while (_pending.Count > 0)
        {
            var batch = _pending[^1];
            var mapped = backend.TryMapReadbackBuffer(batch.Buffer);
            if (mapped.Data == null)
                return false;

            var candidatesBeforeBatch = _candidates;
            var data = mapped.AsSpan();
            for (var i = 0; i < batch.Count; i++)
            {
                var args = data.Slice(i * batch.Stride, 8);
                Add(batch.Topology, BinaryPrimitives.ReadUInt32LittleEndian(args), BinaryPrimitives.ReadUInt32LittleEndian(args[4..]));
            }

            // Compact LOD commands can discard the index count as well as the instance count.
            if (batch.SourceTriangles is { } sourceTriangles)
            {
                _candidates = candidatesBeforeBatch + sourceTriangles;
                if (batch.BaselineTriangles is { } baseline)
                    _baselineAdjustment += (long)baseline - sourceTriangles;
            }

            backend.Unmap(batch.Buffer, 0);
            batch.Buffer.Dispose();
            _pending.RemoveAt(_pending.Count - 1);
        }

        return true;
    }
}
