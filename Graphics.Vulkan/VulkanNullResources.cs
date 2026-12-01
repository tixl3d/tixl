using T3.Graphics;
using Vortice.Vulkan;
using static Vortice.Vulkan.Vulkan;

namespace T3.Graphics.Vulkan;

/// <summary>
/// Placeholders for bindings a shader declares but a draw leaves unset. D3D11 read zeros from an unbound
/// slot and TiXL's operators rely on it — a disposed texture, an optional input, a slot cleared by an
/// enclosing operator. Vulkan would read an undefined descriptor, so it gets these instead.
/// </summary>
internal sealed unsafe class VulkanNullResources : IDisposable
{
    internal VulkanNullResources(VulkanBackend backend)
    {
        _backend = backend;

        var description = new TextureDescription
                              {
                                  Dimension = TextureDimension.Texture2D,
                                  Width = 1,
                                  Height = 1,
                                  Depth = 1,
                                  ArraySize = 1,
                                  MipLevels = 1,
                                  Format = Format.R8G8B8A8_UNorm,
                                  Samples = new SampleDescription(1, 0),
                                  Usage = TextureUsage.Sampled | TextureUsage.Storage | TextureUsage.CopyDestination,
                                  Memory = MemoryKind.DeviceLocal,
                              };

        _sampledTexture = (VulkanTexture)backend.CreateTexture(description, ReadOnlySpan<byte>.Empty, "null texture");
        _storageTexture = (VulkanTexture)backend.CreateTexture(description, ReadOnlySpan<byte>.Empty, "null storage texture");

        var viewDescription = new TextureViewDescription
                                  {
                                      Format = Format.R8G8B8A8_UNorm,
                                      Dimension = TextureDimension.Texture2D,
                                      MipCount = 1,
                                      ArraySize = 1,
                                  };

        _sampledView = (VulkanTextureView)backend.CreateTextureView(_sampledTexture, viewDescription, "null texture view");
        _storageView = (VulkanTextureView)backend.CreateTextureView(_storageTexture, viewDescription, "null storage view");
        // D3D11 samples an unbound slot with its default state: trilinear, clamped, no LOD limit. Many ops bind no sampler
        // and rely on that, e.g. gradient lookups at t = 1 that would wrap to the first color with Repeat.
        _sampler = (VulkanSampler)backend.CreateSampler(new SamplerDescription
                                                            {
                                                                MinFilter = FilterMode.Linear,
                                                                MagFilter = FilterMode.Linear,
                                                                MipFilter = FilterMode.Linear,
                                                                AddressU = AddressMode.ClampToEdge,
                                                                AddressV = AddressMode.ClampToEdge,
                                                                AddressW = AddressMode.ClampToEdge,
                                                                MaxAnisotropy = 1,
                                                            }, "null sampler");

        _buffer = (VulkanBuffer)backend.CreateBuffer(new GpuBufferDescription
                                                         {
                                                             SizeInBytes = 256,
                                                             Usage = BufferUsage.Constant | BufferUsage.Storage,
                                                             Memory = MemoryKind.DeviceLocal,
                                                         },
                                                     ReadOnlySpan<byte>.Empty, "null buffer");

        // Cleared to zero, which is what D3D11 reads from an unbound slot: a new image or buffer holds whatever
        // the memory held before - zeros on some drivers by luck, garbage on Metal. Then both images go into the
        // layout their descriptor claims, and nothing ever writes to them afterwards.
        backend.SubmitOneShot(commandBuffer =>
                              {
                                  ClearToZero(backend, commandBuffer, _sampledTexture);
                                  ClearToZero(backend, commandBuffer, _storageTexture);

                                  if (!_buffer.Buffer.IsNull)
                                      backend.Api.vkCmdFillBuffer(commandBuffer, _buffer.Buffer, 0, VK_WHOLE_SIZE, 0);

                                  VkMemoryBarrier2 cleared = new()
                                                                 {
                                                                     srcStageMask = VkPipelineStageFlags2.Clear,
                                                                     srcAccessMask = VkAccessFlags2.TransferWrite,
                                                                     dstStageMask = VkPipelineStageFlags2.AllCommands,
                                                                     dstAccessMask = VkAccessFlags2.ShaderRead,
                                                                 };
                                  VkDependencyInfo dependency = new() { memoryBarrierCount = 1, pMemoryBarriers = &cleared };
                                  backend.Api.vkCmdPipelineBarrier2(commandBuffer, &dependency);

                                  VulkanBarriers.TransitionImage(backend, commandBuffer, _sampledTexture, VkImageLayout.ShaderReadOnlyOptimal,
                                                                 VkPipelineStageFlags2.AllCommands, VkAccessFlags2.ShaderSampledRead);
                                  VulkanBarriers.TransitionImage(backend, commandBuffer, _storageTexture, VkImageLayout.General,
                                                                 VkPipelineStageFlags2.AllCommands, VkAccessFlags2.ShaderStorageRead);
                              });
    }

    private static void ClearToZero(VulkanBackend backend, VkCommandBuffer commandBuffer, VulkanTexture texture)
    {
        // Out of memory already at the first draw: there is nothing to clear, and the draws read undefined bindings.
        if (texture.Image.IsNull)
            return;

        VulkanBarriers.TransitionImage(backend, commandBuffer, texture, VkImageLayout.TransferDstOptimal,
                                       VkPipelineStageFlags2.Clear, VkAccessFlags2.TransferWrite);

        VkClearColorValue zero = default;
        VkImageSubresourceRange range = new() { aspectMask = VkImageAspectFlags.Color, levelCount = 1, layerCount = 1 };
        backend.Api.vkCmdClearColorImage(commandBuffer, texture.Image, VkImageLayout.TransferDstOptimal, &zero, 1, &range);
    }

    internal VkImageView SampledView => _sampledView.View;
    internal VkImageView StorageView => _storageView.View;
    internal VkSampler Sampler => _sampler.Sampler;
    internal VkBuffer Buffer => _buffer.Buffer;

    public void Dispose()
    {
        _sampledView.Dispose();
        _storageView.Dispose();
        _sampledTexture.Dispose();
        _storageTexture.Dispose();
        _sampler.Dispose();
        _buffer.Dispose();
    }

    private readonly VulkanBackend _backend;
    private readonly VulkanTexture _sampledTexture;
    private readonly VulkanTexture _storageTexture;
    private readonly VulkanTextureView _sampledView;
    private readonly VulkanTextureView _storageView;
    private readonly VulkanSampler _sampler;
    private readonly VulkanBuffer _buffer;
}
