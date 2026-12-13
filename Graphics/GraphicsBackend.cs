namespace T3.Graphics;

/// <summary>
/// What a backend has to provide. Shaped after Vulkan, not D3D11: resources are created with explicit usage,
/// state is baked into pipelines, work is recorded into a command list and a frame has a beginning and an end.
/// The compatibility layer in T3.Graphics.Compat translates D3D11-style calls into this; new code calls it
/// directly.
/// </summary>
public interface IGraphicsBackend : IDisposable
{
    string AdapterName { get; }

    /// <summary>
    /// Backend, API version and adapter in one line, for the About dialog and crash reports. Defaults to the
    /// adapter alone where the backend has nothing more specific to say.
    /// </summary>
    string BackendDescription => AdapterName;

    /// <summary>The driver's name and version, e.g. "radv Mesa 26.0.1"; empty where the API doesn't report it.</summary>
    string DriverDescription => string.Empty;

    /// <summary>
    /// How many resources the backend is holding. A count that climbs while the graph does the same work every
    /// frame is a leak, which is otherwise only visible once the process exits. Zero where a backend does not
    /// track them.
    /// </summary>
    int LiveResourceCount => 0;

    /// <summary>
    /// The native device, for the libraries TiXL hands it to: FFmpeg's hardware decoder, Spout, NDI. Zero on
    /// a backend that has no such handle, and every one of those features is Windows-only anyway.
    /// </summary>
    IntPtr NativeDeviceHandle { get; }

    /// <summary>
    /// Lets another thread use the device safely. D3D11 has a switch for this; Vulkan is thread-safe for the
    /// calls TiXL makes off the render thread, so it has nothing to turn on.
    /// </summary>
    void SetMultithreadProtected(bool enabled);

    /// <summary>
    /// Wraps a texture another library created. Null where the backend cannot: on Vulkan this needs an
    /// external-memory import, and the features that want it do not run there yet.
    /// </summary>
    GpuTexture? AdoptTexture(IntPtr nativeHandle, in TextureDescription description, string? label = null);

    /// <summary>
    /// Opens a 2D texture another Direct3D 11 device shares through a legacy (non-NT) share handle, which is
    /// what Spout publishes. The result references the shared memory and is the caller's to dispose. Null
    /// where the backend or the device cannot: such handles exist on Windows only. Access is not synchronized
    /// here; the sharing protocol's own mutex has to guard every read and write.
    /// </summary>
    GpuTexture? AdoptSharedTexture(IntPtr sharedHandle, in TextureDescription description, string? label = null);

    /// <summary>
    /// Resource creation is thread-safe. TiXL loads images and builds buffers on worker threads while the
    /// main thread renders, and that has to keep working.
    /// </summary>
    GpuTexture CreateTexture(in TextureDescription description, ReadOnlySpan<byte> initialData, string? label = null);

    /// <summary>
    /// Creates a texture whose mips, array slices or volume slices are supplied separately. A DDS file
    /// arrives this way, and generating the mips instead would change what the project looks like.
    /// </summary>
    /// <remarks>
    /// The subresources are ordered as D3D11 orders them: mip 0..n of slice 0, then of slice 1, and so on.
    /// </remarks>
    GpuTexture CreateTexture(in TextureDescription description, ReadOnlySpan<SubresourceData> initialData, string? label = null);

    GpuBuffer CreateBuffer(in GpuBufferDescription description, ReadOnlySpan<byte> initialData, string? label = null);
    GpuTextureView CreateTextureView(GpuTexture texture, in TextureViewDescription description, string? label = null);
    GpuSampler CreateSampler(in SamplerDescription description, string? label = null);
    /// <summary>
    /// <paramref name="bindings"/> is what the shader declares, from the compiler's reflection. Vulkan needs
    /// it before a pipeline exists, because the descriptor set layout is part of the pipeline layout and has
    /// to name every resource the shader uses — including ones a draw happens to leave unbound. D3D11 ignores it.
    /// </summary>
    GpuShader CreateShader(ShaderStage stage, ReadOnlySpan<byte> code, string entryPoint, ReadOnlySpan<ShaderBinding> bindings = default,
                           string? label = null);

    /// <summary>
    /// Creates the chain of images a window is presented from. Null when the window cannot be presented to,
    /// which the caller reports rather than crashing on.
    /// </summary>
    GpuSwapchain? CreateSwapchain(in SwapchainDescription description, in SurfaceTarget target, string? label = null);

    /// <summary>
    /// Cached by description; calling this per draw is the expected usage. Null when this device cannot build
    /// it (a geometry shader on Metal); the failure is reported once and the draw is skipped.
    /// </summary>
    GpuPipeline? GetOrCreatePipeline(in GraphicsPipelineDescription description);

    GpuPipeline? GetOrCreatePipeline(in ComputePipelineDescription description);

    /// <summary>True if the device can actually do this; topology and format support differ between drivers.</summary>
    bool Supports(Topology topology);

    /// <summary>True if the device supports every usage in <paramref name="usage"/>; <see cref="TextureUsage.None"/> asks whether the format can be created at all.</summary>
    bool Supports(Format format, TextureUsage usage);

    /// <summary>Null where the device cannot time GPU work; the measuring code then reports nothing.</summary>
    GpuQuery? CreateQuery(GpuQueryKind kind, string? label = null);

    /// <summary>
    /// Reads a query without waiting or flushing. False until the GPU has finished the frame that recorded it,
    /// and for a query that was never ended.
    /// </summary>
    bool TryGetQueryResult(GpuQuery query, out GpuQueryResult result);

    /// <summary>
    /// Starts a frame: retires the resources whose last user has finished and resets the upload ring.
    /// D3D11 has no equivalent, so the compatibility layer calls it from the render loop.
    /// </summary>
    ICommandList BeginFrame();

    /// <summary>Submits the frame's work and presents if a swapchain is attached.</summary>
    void EndFrame(ICommandList commands);

    /// <summary>
    /// Submits what has been recorded and blocks until the GPU has finished it; recording continues afterwards.
    /// For measurements that need the wall-clock time of a piece of GPU work, such as the benchmark suite.
    /// </summary>
    void WaitForGpu();

    /// <summary>
    /// Blocks until the GPU has finished with the resource and maps it for reading. The operators that copy,
    /// flush and map in the same frame (colour picking, point readback, video export, the visual tests) need
    /// exactly this, stall included; everything else should use <see cref="ReadbackAsync"/>.
    /// </summary>
    MappedMemory MapForRead(GpuResource resource, int subresource);

    void Unmap(GpuResource resource, int subresource);

    /// <summary>
    /// Copies a resource into CPU-visible memory and completes once the GPU is done with it. Screenshots, the
    /// visual test suite and readback operators use this instead of stalling the device.
    /// </summary>
    Task<ReadbackResult> ReadbackAsync(GpuTexture texture, int mipLevel, int arraySlice, CancellationToken cancellation = default);

    Task<ReadbackResult> ReadbackAsync(GpuBuffer buffer, CancellationToken cancellation = default);

    /// <summary>
    /// How much of the GPU's budget is in use. D3D11 pages resources out by itself; Vulkan does not, so
    /// callers that can free caches subscribe to <see cref="MemoryPressure"/> and act on it.
    /// </summary>
    MemoryReport QueryMemory();

    /// <summary>Raised when allocation is close to the budget, before an allocation actually fails.</summary>
    event Action<MemoryReport>? MemoryPressure;
}

/// <summary>
/// Recorded work. One per frame on the main thread to start with — the interface allows more, but nothing in
/// TiXL records in parallel today, and the compatibility layer assumes a single list because D3D11's immediate
/// context is single-threaded anyway.
/// </summary>
public interface ICommandList
{
    /// <summary>
    /// Begins rendering into the given views (dynamic rendering: no framebuffer object, no render pass).
    /// The pipeline used inside has to match their formats.
    /// </summary>
    void BeginRendering(ReadOnlySpan<GpuTextureView> colorTargets, GpuTextureView? depthTarget);

    void EndRendering();

    void Clear(GpuTextureView target, System.Numerics.Vector4 color);
    void ClearDepthStencil(GpuTextureView target, float depth, byte stencil, bool clearDepth, bool clearStencil);

    void SetViewport(in Viewport viewport);
    void SetScissor(in ScissorRect rect);
    void SetBlendConstants(System.Numerics.Vector4 factor, uint sampleMask);
    void SetStencilReference(int reference);

    void SetPipeline(GpuPipeline pipeline);

    /// <summary>
    /// Binds everything one shader stage reads or writes. <paramref name="stage"/> says which stage's slot
    /// space the slots belong to, and each <see cref="Binding.Slot"/> is the register shift inside it
    /// (s→0, b→16, t→32, u→160); <see cref="ShaderSlots"/> holds the table, and the backend resolves it to
    /// whatever its shaders were compiled with.
    /// </summary>
    void SetBindings(ShaderStage stage, ReadOnlySpan<Binding> bindings);

    /// <summary>
    /// Writes into the frame's upload ring and binds the result. Replaces D3D11's map/discard on a dynamic
    /// buffer, which is how nearly every TiXL operator updates its constants.
    /// </summary>
    void SetInlineConstants(ShaderStage stage, int slot, ReadOnlySpan<byte> data);

    /// <summary>
    /// Hands out memory for a whole-resource overwrite that never waits on the GPU. This is D3D11's
    /// Map(WriteDiscard): the backend takes a fresh region from the frame's upload ring and points the
    /// resource at it, so the write cannot collide with a draw that is still reading the old contents.
    /// </summary>
    MappedMemory MapForDiscard(GpuResource resource, int subresource);

    void Unmap(GpuResource resource, int subresource);

    /// <summary>Uploads into a region of a resource, as UpdateSubresource does.</summary>
    void UpdateResource(GpuResource resource, int subresource, ReadOnlySpan<byte> data, int rowPitch, int slicePitch);

    void SetVertexBuffers(int startSlot, ReadOnlySpan<VertexBufferView> buffers);
    void SetIndexBuffer(GpuBuffer? buffer, Format format, int offset);

    void Draw(int vertexCount, int instanceCount, int firstVertex, int firstInstance);
    void DrawIndexed(int indexCount, int instanceCount, int firstIndex, int vertexOffset, int firstInstance);
    /// <summary>
    /// Draws <paramref name="drawCount"/> records of 4 uints (vertex count, instance count, first vertex, first
    /// instance) that lie <paramref name="stride"/> bytes apart. Backends without multi-draw indirect issue one
    /// draw per record, which gives the same result at a higher CPU cost.
    /// </summary>
    void DrawIndirect(GpuBuffer arguments, int offset, int drawCount, int stride);

    /// <summary>
    /// Like <see cref="DrawIndirect"/> with records of 5 values (index count, instance count, first index, vertex
    /// offset, first instance) read through the bound index buffer.
    /// </summary>
    void DrawIndexedIndirect(GpuBuffer arguments, int offset, int drawCount, int stride);
    void Dispatch(int groupsX, int groupsY, int groupsZ);
    void DispatchIndirect(GpuBuffer arguments, int offset);

    void CopyTexture(GpuTexture source, GpuTexture destination);
    void CopyBuffer(GpuBuffer source, int sourceOffset, GpuBuffer destination, int destinationOffset, int size);

    /// <summary>Copies one subresource into another at an offset, which is how a texture array is filled.</summary>
    void CopyTextureRegion(GpuTexture source, int sourceSubresource, GpuTexture destination, int destinationSubresource, int x, int y, int z);
    void ResolveTexture(GpuTexture source, int sourceSubresource, GpuTexture destination, int destinationSubresource, Format format);
    void GenerateMips(GpuTextureView view);

    /// <summary>
    /// Groups draws in RenderDoc and in GPU profiles. TiXL already names its passes for the profiler, so the
    /// names exist; they just have nowhere to go under D3D11 without an annotation interface.
    /// </summary>
    void PushDebugGroup(string name);

    void PopDebugGroup();

    /// <summary>Opens a disjoint query; timestamps only need <see cref="EndQuery"/>.</summary>
    void BeginQuery(GpuQuery query);

    /// <summary>Records a timestamp, or closes a disjoint query.</summary>
    void EndQuery(GpuQuery query);
}

/// <summary>CPU memory for one mip or slice of a texture being created.</summary>
public readonly record struct SubresourceData(IntPtr Data, int RowPitch, int SlicePitch);

/// <summary>One resource a shader declares, as the shader compiler reports it.</summary>
public readonly record struct ShaderBinding(int Set, int Slot, BindingKind Kind, string Name);

public enum BindingKind
{
    ConstantBuffer,
    SampledTexture,
    StorageTexture,
    StructuredBuffer,
    StorageBuffer,
    Sampler,
}

/// <summary>One shader binding. A struct so a draw can pass a stack-allocated span and allocate nothing.</summary>
public readonly record struct Binding
{
    public BindingKind Kind { get; init; }

    /// <summary>The index the shader was compiled with, after the register shifts.</summary>
    public int Slot { get; init; }

    public GpuTextureView? TextureView { get; init; }
    public GpuBuffer? Buffer { get; init; }
    public GpuSampler? Sampler { get; init; }

    /// <summary>Byte range inside <see cref="Buffer"/>. A zero size means the rest of the buffer.</summary>
    public int BufferOffset { get; init; }

    public int BufferSize { get; init; }

    /// <summary>For append/consume and counter buffers; -1 leaves the counter alone, as D3D11's -1 does.</summary>
    public int InitialCount { get; init; }
}

public readonly record struct VertexBufferView(GpuBuffer? Buffer, int Stride, int Offset);

public struct Viewport(float x, float y, float width, float height, float minDepth = 0f, float maxDepth = 1f)
{
    public float X = x;
    public float Y = y;
    public float Width = width;
    public float Height = height;
    public float MinDepth = minDepth;
    public float MaxDepth = maxDepth;
}

public struct ScissorRect(int x, int y, int width, int height)
{
    public int X = x;
    public int Y = y;
    public int Width = width;
    public int Height = height;

    // D3D11 describes a rectangle by its edges and TiXL's operators do too, so both spellings exist.
    public int Left
    {
        get => X;
        set
        {
            Width += X - value;
            X = value;
        }
    }

    public int Top
    {
        get => Y;
        set
        {
            Height += Y - value;
            Y = value;
        }
    }

    public int Right
    {
        get => X + Width;
        set => Width = value - X;
    }

    public int Bottom
    {
        get => Y + Height;
        set => Height = value - Y;
    }

    public static ScissorRect FromEdges(int left, int top, int right, int bottom) => new(left, top, right - left, bottom - top);
}

/// <summary>CPU-visible copy of a resource, valid until disposed.</summary>
public readonly struct ReadbackResult(ReadOnlyMemory<byte> data, int rowPitch, int slicePitch, IDisposable? owner) : IDisposable
{
    public readonly ReadOnlyMemory<byte> Data = data;
    public readonly int RowPitch = rowPitch;
    public readonly int SlicePitch = slicePitch;
    private readonly IDisposable? _owner = owner;

    public void Dispose() => _owner?.Dispose();
}

/// <summary>CPU-visible memory of a mapped resource, valid until the matching Unmap.</summary>
public readonly unsafe struct MappedMemory(void* data, int rowPitch, int slicePitch, int sizeInBytes)
{
    public readonly void* Data = data;
    public readonly int RowPitch = rowPitch;
    public readonly int SlicePitch = slicePitch;
    public readonly int SizeInBytes = sizeInBytes;

    public Span<byte> AsSpan() => new(Data, SizeInBytes);
}

public readonly record struct MemoryReport(long BudgetBytes, long UsedBytes, long ResourceBytes)
{
    public float Pressure => BudgetBytes <= 0 ? 0f : (float)((double)UsedBytes / BudgetBytes);
}
