using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using T3.Graphics;
using Vortice.Vulkan;
using static Vortice.Vulkan.Vulkan;

namespace T3.Graphics.Vulkan;

/// <summary>
/// How the backend is created. Everything here has to be decided before the instance exists.
/// </summary>
public sealed record VulkanBackendOptions
{
    public bool EnableValidation { get; init; }

    /// <summary>
    /// Instance extensions a surface will need, from the window library. Empty for a headless backend, which
    /// can then create no swapchain.
    /// </summary>
    public IReadOnlyList<string> InstanceExtensions { get; init; } = [];
}

/// <summary>
/// The backend API on Vulkan 1.3: dynamic rendering, synchronization2 and push descriptors, which is what
/// lets a D3D11-shaped caller keep its "set some state, then draw" habits without a render pass or a
/// descriptor pool in sight.
/// </summary>
/// <remarks>
/// Headless — no surface and no swapchain. Presentation belongs to the window layer and comes with the
/// editor; everything below renders to textures and reads them back, which is also what the tests need.
/// </remarks>
public sealed unsafe class VulkanBackend : IGraphicsBackend, IDisposable
{
    public VulkanBackend(bool enableValidation = false) : this(new VulkanBackendOptions { EnableValidation = enableValidation })
    {
    }

    public VulkanBackend(VulkanBackendOptions options)
    {
        var loaderPath = VulkanLoader.FindLibraryPath();
        (loaderPath != null ? vkInitialize(loaderPath) : vkInitialize()).CheckResult();

        var enableValidation = options.EnableValidation;
        var layers = new List<VkUtf8String>();

        // The window layer names what a surface needs on this platform — VK_KHR_surface plus a Wayland, Xlib
        // or Win32 one. The graphics layer cannot know which, and an instance cannot gain them later.
        var extensions = new List<string>(options.InstanceExtensions);

        var validationEnabled = enableValidation && IsLayerAvailable(ValidationLayerName);

        if (validationEnabled)
        {
            layers.Add(ValidationLayerName);
            // Spelled out: the constant is a span wrapper whose ToString is not the extension's name.
            extensions.Add("VK_EXT_debug_utils");
        }
        else if (enableValidation)
        {
            GraphicsLog.WarnOnce("The Vulkan validation layer is not installed; running without it.");
        }

        // MoltenVK is not a conformant driver, and the loader hides such drivers unless the instance opts in.
        // SDL already asks for the extension on macOS; the flag is ours to set.
        // Reading a surface's present-timing capabilities needs the extended capability query.
        _hasSurfaceCapabilities2 = options.InstanceExtensions.Count > 0 && IsInstanceExtensionAvailable(SurfaceCapabilities2Name);
        if (_hasSurfaceCapabilities2 && !extensions.Contains(SurfaceCapabilities2Name))
            extensions.Add(SurfaceCapabilities2Name);

        var enumeratePortability = IsInstanceExtensionAvailable(PortabilityEnumerationName);
        if (enumeratePortability && !extensions.Contains(PortabilityEnumerationName))
            extensions.Add(PortabilityEnumerationName);

        VkUtf8ReadOnlyString applicationName = "TiXL"u8;
        VkApplicationInfo applicationInfo = new()
                                                {
                                                    pApplicationName = applicationName,
                                                    pEngineName = applicationName,
                                                    apiVersion = VkVersion.Version_1_3,
                                                };

        using var layerNames = new VkStringArray(layers);
        using var extensionNames = new VkStringArray(extensions);

        VkInstanceCreateInfo instanceInfo = new()
                                                {
                                                    pApplicationInfo = &applicationInfo,
                                                    flags = enumeratePortability ? VkInstanceCreateFlags.EnumeratePortabilityKHR : VkInstanceCreateFlags.None,
                                                    enabledLayerCount = layerNames.Length,
                                                    ppEnabledLayerNames = layerNames,
                                                    enabledExtensionCount = extensionNames.Length,
                                                    ppEnabledExtensionNames = extensionNames,
                                                };

        VkDebugUtilsMessengerCreateInfoEXT debugInfo = new()
                                                           {
                                                               messageSeverity = VkDebugUtilsMessageSeverityFlagsEXT.Error
                                                                                 | VkDebugUtilsMessageSeverityFlagsEXT.Warning,
                                                               messageType = VkDebugUtilsMessageTypeFlagsEXT.General
                                                                             | VkDebugUtilsMessageTypeFlagsEXT.Validation
                                                                             | VkDebugUtilsMessageTypeFlagsEXT.Performance,
                                                               pfnUserCallback = &OnDebugMessage,
                                                           };

        // Attached to the create info as well, so errors during instance creation are reported too. Those come
        // from the loader (a layer that fails to load) rather than from validation, so they are marked as not
        // to be counted - the count is process-wide and other backends' tests compare against it.
        VkDebugUtilsMessengerCreateInfoEXT instanceDebugInfo = debugInfo;
        instanceDebugInfo.pUserData = (void*)InstanceCreationMarker;
        if (validationEnabled)
            instanceInfo.pNext = &instanceDebugInfo;

        var instanceResult = vkCreateInstance(&instanceInfo, out _instance);

        // The layer's manifest can be found while its library is not: Homebrew's names a bare dylib that macOS
        // only finds with DYLD_FALLBACK_LIBRARY_PATH=/opt/homebrew/lib. Validation is a debugging aid, so
        // losing it must not cost the device.
        if (instanceResult == VkResult.ErrorLayerNotPresent && validationEnabled)
        {
            GraphicsLog.WarnOnce("The Vulkan validation layer is installed but failed to load; running without it.");
            validationEnabled = false;
            instanceInfo.enabledLayerCount = 0;
            instanceInfo.pNext = null;
            using var extensionsWithoutDebug = new VkStringArray(extensions.Where(name => name != "VK_EXT_debug_utils").ToList());
            instanceInfo.enabledExtensionCount = extensionsWithoutDebug.Length;
            instanceInfo.ppEnabledExtensionNames = extensionsWithoutDebug;
            instanceResult = vkCreateInstance(&instanceInfo, out _instance);
        }

        instanceResult.CheckResult();
        InstanceApi = GetApi(_instance);

        if (validationEnabled)
            InstanceApi.vkCreateDebugUtilsMessengerEXT(&debugInfo, null, out _debugMessenger).CheckResult();

        _debugNamesAvailable = validationEnabled;

        PhysicalDevice = PickPhysicalDevice(out _queueFamilyIndex, out var supportsMemoryBudget, out var supportsSwapchain);
        _supportsMemoryBudget = supportsMemoryBudget;
        _supportsSwapchain = supportsSwapchain;

        InstanceApi.vkGetPhysicalDeviceProperties(PhysicalDevice, out var properties);
        AdapterName = new VkUtf8String(properties.deviceName).ToString() ?? string.Empty;
        BackendDescription = $"Vulkan {properties.apiVersion.Major}.{properties.apiVersion.Minor}."
                             + $"{properties.apiVersion.Patch} on {AdapterName}";
        _limits = properties.limits;
        DriverDescription = ReadDriverDescription(PhysicalDevice);

        var priority = 1f;
        VkDeviceQueueCreateInfo queueInfo = new()
                                                {
                                                    queueFamilyIndex = _queueFamilyIndex,
                                                    queueCount = 1,
                                                    pQueuePriorities = &priority,
                                                };

        List<VkUtf8String> deviceExtensions = [VK_KHR_PUSH_DESCRIPTOR_EXTENSION_NAME];

        if (supportsMemoryBudget)
            deviceExtensions.Add(VK_EXT_MEMORY_BUDGET_EXTENSION_NAME);

        // The spec requires enabling it wherever it is advertised, together with the subset features used.
        var isPortabilitySubset = HasDeviceExtension(PhysicalDevice, VK_KHR_PORTABILITY_SUBSET_EXTENSION_NAME);
        if (isPortabilitySubset)
            deviceExtensions.Add(VK_KHR_PORTABILITY_SUBSET_EXTENSION_NAME);

        // MoltenVK does not refresh the buffer sizes behind OpArrayLength for push descriptors, so every
        // GetDimensions on a structured buffer reads 0 - and nearly every point operator bounds its threads
        // with it. Ordinary descriptor sets carry the sizes. Fixed upstream in MoltenVK PR #2827.
        UsesPushDescriptors = !isPortabilitySubset;

        // Only when the instance can make a surface at all: VK_KHR_swapchain requires VK_KHR_surface, and a
        // headless instance was not given it. A window that appears later needs the extensions up front,
        // which is why the caller passes them when it has a window in mind.
        if (_supportsSwapchain && options.InstanceExtensions.Count > 0)
            deviceExtensions.Add(VK_KHR_SWAPCHAIN_EXTENSION_NAME);
        else
            _supportsSwapchain = false;

        // Lets a swapchain block until its previous present reached the display - the one wait per frame that
        // paces the loop to the refresh, like D3D11's frame-latency waitable. Without it the fence and acquire
        // waits only throttle a frame or two late, and on Windows the loop runs its frames in pairs.
        SupportsPresentWait = _supportsSwapchain
                              && HasDeviceExtension(PhysicalDevice, VK_KHR_PRESENT_ID_EXTENSION_NAME)
                              && HasDeviceExtension(PhysicalDevice, VK_KHR_PRESENT_WAIT_EXTENSION_NAME);
        if (SupportsPresentWait)
        {
            deviceExtensions.Add(VK_KHR_PRESENT_ID_EXTENSION_NAME);
            deviceExtensions.Add(VK_KHR_PRESENT_WAIT_EXTENSION_NAME);
        }

        // Reports when each present actually reached the screen, so frame timing can count dropped refreshes
        // instead of guessing them from when frames start.
        // TIXL_PRESENT_TIMING=0 turns it off, for a driver whose reports or present path misbehave with it.
        SupportsPresentTiming = SupportsPresentWait
                                && Environment.GetEnvironmentVariable("TIXL_PRESENT_TIMING") != "0"
                                && _hasSurfaceCapabilities2
                                && HasDeviceExtension(PhysicalDevice, PresentTimingName)
                                && HasDeviceExtension(PhysicalDevice, PresentId2Name)
                                && HasDeviceExtension(PhysicalDevice, CalibratedTimestampsName)
                                && HasPresentTimingFeatures();
        if (SupportsPresentTiming)
        {
            deviceExtensions.Add(PresentTimingName);
            deviceExtensions.Add(PresentId2Name);
            deviceExtensions.Add(CalibratedTimestampsName);
        }

        // Direct3D share handles exist on Windows only. The rest of external memory is core since Vulkan 1.1.
        _supportsWin32ExternalMemory = OperatingSystem.IsWindows()
                                       && HasDeviceExtension(PhysicalDevice, VK_KHR_EXTERNAL_MEMORY_WIN32_EXTENSION_NAME);
        if (_supportsWin32ExternalMemory)
            deviceExtensions.Add(VK_KHR_EXTERNAL_MEMORY_WIN32_EXTENSION_NAME);

        using var deviceExtensionNames = new VkStringArray(deviceExtensions);

        VkPhysicalDevicePortabilitySubsetFeaturesKHR portabilityFeatures = new();
        VkPhysicalDeviceVulkan13Features supported13 = new() { pNext = isPortabilitySubset ? &portabilityFeatures : null };
        VkPhysicalDeviceVulkan12Features supported12 = new() { pNext = &supported13 };
        VkPhysicalDeviceFeatures2 supported = new() { pNext = &supported12 };
        InstanceApi.vkGetPhysicalDeviceFeatures2(PhysicalDevice, &supported);

        // shaderIntegerDotProduct is not something TiXL's shaders ask for, but slang emits the DotProduct
        // capability on its own. Without the feature enabled the module is invalid, vkCreateShaderModule
        // rejects it, and the draw silently renders nothing at all.
        // Whatever subset the device supports is enabled as reported; the gaps are logged once.
        if (isPortabilitySubset)
            LogPortabilityGaps(portabilityFeatures);

        _supportsMipLodBias = !isPortabilitySubset || portabilityFeatures.samplerMipLodBias;

        VkPhysicalDevicePresentTimingFeaturesEXT presentTimingFeatures = new()
                                                                             {
                                                                                 pNext = isPortabilitySubset ? &portabilityFeatures : null,
                                                                                 presentTiming = true,
                                                                             };
        VkPhysicalDevicePresentId2FeaturesKHR presentId2Features = new() { pNext = &presentTimingFeatures, presentId2 = true };
        VkPhysicalDevicePresentWaitFeaturesKHR presentWaitFeatures = new()
                                                                         {
                                                                             pNext = SupportsPresentTiming
                                                                                         ? &presentId2Features
                                                                                         : isPortabilitySubset ? &portabilityFeatures : null,
                                                                             presentWait = true,
                                                                         };
        VkPhysicalDevicePresentIdFeaturesKHR presentIdFeatures = new() { pNext = &presentWaitFeatures, presentId = true };

        VkPhysicalDeviceVulkan13Features features13 = new()
                                                          {
                                                              pNext = SupportsPresentWait ? &presentIdFeatures : (isPortabilitySubset ? &portabilityFeatures : null),
                                                              dynamicRendering = true,
                                                              synchronization2 = true,
                                                              shaderIntegerDotProduct = supported13.shaderIntegerDotProduct,
                                                          };

        // scalarBlockLayout lets a structured buffer keep D3D's tight packing; shaderDrawParameters is what
        // makes SV_VertexID mean the same thing it does in D3D. The optional two are D3D11 features TiXL uses
        // where the device has them: MIRROR_ONCE addressing, and writing SV_RenderTargetArrayIndex from a
        // vertex shader for layered targets.
        VkPhysicalDeviceVulkan12Features features12 = new()
                                                          {
                                                              pNext = &features13,
                                                              scalarBlockLayout = true,
                                                              samplerMirrorClampToEdge = supported12.samplerMirrorClampToEdge,
                                                              shaderOutputLayer = supported12.shaderOutputLayer,
                                                          };
        VkPhysicalDeviceVulkan11Features features11 = new() { pNext = &features12, shaderDrawParameters = true };
        VkPhysicalDeviceFeatures2 features2 = new() { pNext = &features11 };
        // D3D11 guarantees that reading past the end of a buffer returns zero, and TiXL's shaders rely on it -
        // a point or vertex index one past the last element is common. Vulkan leaves that undefined unless
        // this is on, and an undefined read faults the device rather than returning anything.
        features2.features.robustBufferAccess = true;
        features2.features.samplerAnisotropy = true;
        features2.features.depthClamp = true;
        features2.features.fillModeNonSolid = true;
        features2.features.independentBlend = true;
        // Metal has no geometry shaders. Only the cubemap operators use them; their pipelines fail on
        // their own where the feature is missing, which is better than no device at all.
        features2.features.geometryShader = supported.features.geometryShader;
        _supportsGeometryShader = supported.features.geometryShader;
        // Chunk draws store the point index in firstInstance, so multi-draw is only useful with both.
        features2.features.multiDrawIndirect = supported.features.multiDrawIndirect;
        features2.features.drawIndirectFirstInstance = supported.features.drawIndirectFirstInstance;
        SupportsMultiDrawIndirect = supported.features.multiDrawIndirect && supported.features.drawIndirectFirstInstance;

        VkDeviceCreateInfo deviceInfo = new()
                                            {
                                                pNext = &features2,
                                                queueCreateInfoCount = 1,
                                                pQueueCreateInfos = &queueInfo,
                                                enabledExtensionCount = deviceExtensionNames.Length,
                                                ppEnabledExtensionNames = deviceExtensionNames,
                                            };

        InstanceApi.vkCreateDevice(PhysicalDevice, &deviceInfo, null, out _device).CheckResult();

        // Apple GPUs have no D24S8; D32S8 holds everything it would.
        InstanceApi.vkGetPhysicalDeviceFormatProperties(PhysicalDevice, VkFormat.D24UnormS8Uint, out var d24Properties);
        VulkanConvert.SupportsD24S8 = (d24Properties.optimalTilingFeatures & VkFormatFeatureFlags.DepthStencilAttachment) != 0;
        Api = GetApi(_instance, _device);
        Api.vkGetDeviceQueue(_queueFamilyIndex, 0, out _queue);

        VkCommandPoolCreateInfo poolInfo = new()
                                               {
                                                   flags = VkCommandPoolCreateFlags.ResetCommandBuffer,
                                                   queueFamilyIndex = _queueFamilyIndex,
                                               };

        for (var i = 0; i < FramesInFlight; i++)
        {
            Api.vkCreateCommandPool(&poolInfo, null, out _frames[i].Pool).CheckResult();
            Api.vkAllocateCommandBuffer(_frames[i].Pool, out _frames[i].CommandBuffer).CheckResult();

            VkFenceCreateInfo fenceInfo = new() { flags = VkFenceCreateFlags.Signaled };
            Api.vkCreateFence(&fenceInfo, null, out _frames[i].Fence).CheckResult();

            _frames[i].Retired = [];
            _frames[i].DescriptorPools = [];
        }

        _commands = new VulkanCommandList(this);
    }

    internal readonly VkInstanceApi InstanceApi;
    internal readonly VkDeviceApi Api;
    internal readonly VkPhysicalDevice PhysicalDevice;

    public string AdapterName { get; }

    /// <summary>False on Metal. Pipelines are then built without their geometry stage.</summary>
    internal bool SupportsGeometryShader => _supportsGeometryShader;

    /// <summary>False on MoltenVK; descriptors are then written into per-frame sets instead.</summary>
    internal bool UsesPushDescriptors { get; }

    /// <summary>Whether swapchains can wait for a present to reach the display (VK_KHR_present_wait).</summary>
    internal bool SupportsPresentWait { get; }

    /// <summary>VK_EXT_present_timing is enabled; whether a surface supports it is up to the swapchain to ask.</summary>
    internal bool SupportsPresentTiming { get; }

    private bool HasPresentTimingFeatures()
    {
        VkPhysicalDevicePresentTimingFeaturesEXT presentTiming = new();
        VkPhysicalDevicePresentId2FeaturesKHR presentId2 = new() { pNext = &presentTiming };
        VkPhysicalDeviceFeatures2 features = new() { pNext = &presentId2 };
        InstanceApi.vkGetPhysicalDeviceFeatures2(PhysicalDevice, &features);
        return presentTiming.presentTiming && presentId2.presentId2;
    }

    private readonly bool _hasSurfaceCapabilities2;
    public string BackendDescription { get; }

    public string DriverDescription { get; }

    private string ReadDriverDescription(VkPhysicalDevice physicalDevice)
    {
        VkPhysicalDeviceVulkan12Properties vulkan12 = new();
        VkPhysicalDeviceProperties2 properties2 = new() { pNext = &vulkan12 };
        InstanceApi.vkGetPhysicalDeviceProperties2(physicalDevice, &properties2);
        var name = new VkUtf8String(vulkan12.driverName).ToString() ?? string.Empty;
        var info = new VkUtf8String(vulkan12.driverInfo).ToString() ?? string.Empty;
        return info.Length > 0 ? $"{name} {info}" : name;
    }

    /// <summary>Zero: a VkDevice is not what the libraries asking for this expect.</summary>
    public IntPtr NativeDeviceHandle => IntPtr.Zero;

    /// <summary>
    /// Nothing to switch on. Vulkan lets any thread create resources and record into its own command buffer;
    /// what it does not allow is two threads sharing one, which the backend already avoids.
    /// </summary>
    public void SetMultithreadProtected(bool enabled)
    {
    }

    public GpuTexture? AdoptTexture(IntPtr nativeHandle, in TextureDescription description, string? label = null)
    {
        GraphicsLog.WarnOnce("Vulkan cannot wrap another library's native texture; it has to be shared by handle instead.");
        return null;
    }

    public GpuTexture? AdoptSharedTexture(IntPtr sharedHandle, in TextureDescription description, string? label = null)
    {
        if (sharedHandle == IntPtr.Zero)
            return null;

        if (!_supportsWin32ExternalMemory)
        {
            GraphicsLog.WarnOnce("This Vulkan device cannot import Direct3D shared textures (VK_KHR_external_memory_win32 is missing).");
            return null;
        }

        // Legacy handles are the only kind Spout publishes; an NT handle would be the D3D11Texture type instead.
        const VkExternalMemoryHandleTypeFlags handleType = VkExternalMemoryHandleTypeFlags.D3D11TextureKMT;

        var format = VulkanConvert.ToVulkan(description.Format);
        var usage = VulkanConvert.ToVulkan(description.Usage) | VkImageUsageFlags.TransferSrc | VkImageUsageFlags.TransferDst;

        VkPhysicalDeviceExternalImageFormatInfo externalFormatInfo = new() { handleType = handleType };
        VkPhysicalDeviceImageFormatInfo2 formatInfo = new()
                                                          {
                                                              pNext = &externalFormatInfo,
                                                              format = format,
                                                              type = VkImageType.Image2D,
                                                              tiling = VkImageTiling.Optimal,
                                                              usage = usage,
                                                          };
        VkExternalImageFormatProperties externalProperties = new();
        VkImageFormatProperties2 formatProperties = new() { pNext = &externalProperties };

        var formatResult = InstanceApi.vkGetPhysicalDeviceImageFormatProperties2(PhysicalDevice, &formatInfo, &formatProperties);
        var externalFeatures = externalProperties.externalMemoryProperties.externalMemoryFeatures;

        if (formatResult != VkResult.Success || (externalFeatures & VkExternalMemoryFeatureFlags.Importable) == 0)
        {
            GraphicsLog.WarnOnce($"This Vulkan device cannot import a Direct3D shared texture of format {description.Format}.");
            return null;
        }

        VkExternalMemoryImageCreateInfo externalImageInfo = new() { handleTypes = handleType };
        VkImageCreateInfo imageInfo = new()
                                          {
                                              pNext = &externalImageInfo,
                                              imageType = VkImageType.Image2D,
                                              format = format,
                                              extent = new VkExtent3D(Math.Max(1, description.Width), Math.Max(1, description.Height), 1),
                                              mipLevels = 1,
                                              arrayLayers = 1,
                                              samples = VkSampleCountFlags.Count1,
                                              tiling = VkImageTiling.Optimal,
                                              usage = usage,
                                              sharingMode = VkSharingMode.Exclusive,
                                              initialLayout = VkImageLayout.Undefined,
                                          };

        var result = Api.vkCreateImage(&imageInfo, null, out var image);
        if (result != VkResult.Success)
        {
            GraphicsLog.Warning?.Invoke($"Can't create the image for a shared texture: {result}");
            return null;
        }

        Api.vkGetImageMemoryRequirements(image, out var requirements);

        // The handle names memory that already exists, so only the types it can be imported as are valid.
        var memoryTypeBits = requirements.memoryTypeBits;
        VkMemoryWin32HandlePropertiesKHR handleProperties = new();
        if (Api.vkGetMemoryWin32HandlePropertiesKHR(handleType, sharedHandle, &handleProperties) == VkResult.Success
            && (memoryTypeBits & handleProperties.memoryTypeBits) != 0)
        {
            memoryTypeBits &= handleProperties.memoryTypeBits;
        }

        if (!TryFindMemoryType(memoryTypeBits, VkMemoryPropertyFlags.DeviceLocal, VkMemoryPropertyFlags.None, out var memoryTypeIndex)
            && !TryFindMemoryType(memoryTypeBits, VkMemoryPropertyFlags.None, VkMemoryPropertyFlags.None, out memoryTypeIndex))
        {
            Api.vkDestroyImage(image);
            GraphicsLog.Warning?.Invoke("No memory type of this Vulkan device fits the shared texture.");
            return null;
        }

        VkMemoryDedicatedAllocateInfo dedicatedInfo = new() { image = image };
        VkImportMemoryWin32HandleInfoKHR importInfo = new()
                                                          {
                                                              pNext = (externalFeatures & VkExternalMemoryFeatureFlags.DedicatedOnly) != 0
                                                                          ? &dedicatedInfo
                                                                          : null,
                                                              handleType = handleType,
                                                              handle = sharedHandle,
                                                          };
        VkMemoryAllocateInfo allocateInfo = new()
                                                {
                                                    pNext = &importInfo,
                                                    allocationSize = requirements.size,
                                                    memoryTypeIndex = memoryTypeIndex,
                                                };

        result = Api.vkAllocateMemory(&allocateInfo, null, out var memory);
        if (result == VkResult.Success)
        {
            result = Api.vkBindImageMemory(image, memory, 0);
            if (result != VkResult.Success)
                Api.vkFreeMemory(memory);
        }

        if (result != VkResult.Success)
        {
            Api.vkDestroyImage(image);
            GraphicsLog.Warning?.Invoke($"Can't import the shared texture: {result}");
            return null;
        }

        // Not counted against the memory total: the memory belongs to whoever shared the texture.
        SetDebugName(VkObjectType.Image, image.Handle, label);
        return Track(new VulkanTexture(this, image, memory, description, label));
    }

    /// <summary>How many frames may be recorded before the oldest has to have finished.</summary>
    internal const int FramesInFlight = 2;

    /// <summary>Where a frame waits for its swapchain images. Work before it doesn't need the image and can start early.</summary>
    internal const VkPipelineStageFlags2 AcquireWaitStage = VkPipelineStageFlags2.ColorAttachmentOutput;

    #region resources
    public GpuTexture CreateTexture(in TextureDescription description, ReadOnlySpan<byte> initialData, string? label = null)
    {
        var format = VulkanConvert.ToVulkan(description.Format);

        // An image without a format, or with a usage its format lacks, loses the device on first use.
        // Leave it empty like a failed allocation; D3D11 refuses the same textures at creation.
        if (description.Memory == MemoryKind.DeviceLocal && !Supports(description.Format, description.Usage))
        {
            var reason = format == VkFormat.Undefined ? "has no Vulkan equivalent" : $"does not support {description.Usage} on this GPU";
            GraphicsLog.WarnOnce($"Can't create texture '{label}': {description.Format} {reason}.");
            return new VulkanTexture(this, VkImage.Null, VkDeviceMemory.Null, description, label);
        }

        // A staging texture is never bound, only copied to and mapped, so it is a buffer with a texture's
        // description — which is also how D3D11 uses it.
        if (description.Memory != MemoryKind.DeviceLocal)
        {
            var staging = CreateBufferCore(SizeOf(description), VkBufferUsageFlags.TransferSrc | VkBufferUsageFlags.TransferDst,
                                           description.Memory, out var stagingMemory, out var mapped, out var stagingBytes);

            if (staging.IsNull)
            {
                ReportOutOfMemory($"staging texture {description.Width}x{description.Height} {description.Format}");
                return new VulkanTexture(this, VkImage.Null, VkDeviceMemory.Null, description, label);
            }

            AccountAllocation(stagingBytes);
            var stagingTexture = Track(new VulkanTexture(this, VkImage.Null, stagingMemory, description, label)
                                           { StagingBuffer = staging, Mapped = mapped, AllocatedBytes = stagingBytes });

            if (!initialData.IsEmpty)
                initialData.CopyTo(new Span<byte>(mapped, initialData.Length));

            return stagingTexture;
        }

        VkImageCreateInfo imageInfo = new()
                                          {
                                              imageType = description.Dimension switch
                                                              {
                                                                  TextureDimension.Texture1D => VkImageType.Image1D,
                                                                  TextureDimension.Texture3D => VkImageType.Image3D,
                                                                  _                          => VkImageType.Image2D,
                                                              },
                                              format = format,
                                              extent = new VkExtent3D(Math.Max(1, description.Width), Math.Max(1, description.Height),
                                                                      description.Dimension == TextureDimension.Texture3D
                                                                          ? Math.Max(1, description.Depth)
                                                                          : 1),
                                              mipLevels = (uint)Math.Max(1, description.MipLevels),
                                              arrayLayers = (uint)Math.Max(1, description.Dimension == TextureDimension.TextureCube
                                                                                  ? Math.Max(6, description.ArraySize)
                                                                                  : description.ArraySize),
                                              samples = SupportedSampleCount(description),
                                              tiling = VkImageTiling.Optimal,
                                              usage = VulkanConvert.ToVulkan(description.Usage),
                                              sharingMode = VkSharingMode.Exclusive,
                                              initialLayout = VkImageLayout.Undefined,
                                              flags = description.Dimension == TextureDimension.TextureCube
                                                          ? VkImageCreateFlags.CubeCompatible
                                                          : VkImageCreateFlags.None,
                                          };

        if (Api.vkCreateImage(&imageInfo, null, out var image) != VkResult.Success)
        {
            ReportOutOfMemory($"texture {description.Width}x{description.Height} {description.Format}");
            return new VulkanTexture(this, VkImage.Null, VkDeviceMemory.Null, description, label);
        }

        Api.vkGetImageMemoryRequirements(image, out var requirements);

        if (!TryAllocate(requirements, VkMemoryPropertyFlags.DeviceLocal, out var memory))
        {
            Api.vkDestroyImage(image);
            ReportOutOfMemory($"texture {description.Width}x{description.Height} {description.Format}");
            return new VulkanTexture(this, VkImage.Null, VkDeviceMemory.Null, description, label);
        }

        Api.vkBindImageMemory(image, memory, 0).CheckResult();
        AccountAllocation((long)requirements.size);

        var texture = Track(new VulkanTexture(this, image, memory, description, label) { AllocatedBytes = (long)requirements.size });
        SetDebugName(VkObjectType.Image, image.Handle, label);

        if (!initialData.IsEmpty)
            UploadTexture(texture, initialData);

        return texture;
    }

    public GpuTexture CreateTexture(in TextureDescription description, ReadOnlySpan<SubresourceData> initialData, string? label = null)
    {
        var texture = (VulkanTexture)CreateTexture(description, ReadOnlySpan<byte>.Empty, label);

        if (texture.Image.IsNull || initialData.Length == 0)
            return texture;

        // One staging buffer for all of it, then one copy per subresource: mip 0..n of slice 0, then slice 1,
        // in D3D11's order.
        var mipLevels = Math.Max(1, description.MipLevels);
        var arraySize = Math.Max(1, description.Dimension == TextureDimension.TextureCube ? Math.Max(6, description.ArraySize) : description.ArraySize);
        var regions = new VkBufferImageCopy[Math.Min(initialData.Length, mipLevels * arraySize)];

        // Every region's offset has to land on a texel boundary. The small end of a mip chain does not divide
        // evenly - a 640-wide image reaches a 10-byte level - so each subresource starts at an aligned offset
        // rather than wherever the previous one happened to end.
        var alignment = (ulong)Math.Max(1, FormatSizes.BytesPerPixel(description.Format));
        ulong total = 0;

        for (var i = 0; i < regions.Length; i++)
        {
            total = AlignUp(total, alignment) + (ulong)SubresourceByteSize(description, i % mipLevels, initialData[i]);
        }

        var staging = CreateBufferCore(total, VkBufferUsageFlags.TransferSrc, MemoryKind.Upload, out var stagingMemory, out var mapped, out _);
        ulong offset = 0;

        for (var i = 0; i < regions.Length; i++)
        {
            var subresource = initialData[i];
            var size = SubresourceByteSize(description, i % mipLevels, subresource);
            offset = AlignUp(offset, alignment);
            System.Buffer.MemoryCopy((void*)subresource.Data, (byte*)mapped + offset, size, size);

            var mip = i % mipLevels;
            var slice = i / mipLevels;
            var bytesPerPixel = Math.Max(1, FormatSizes.BytesPerPixel(description.Format));

            regions[i] = new VkBufferImageCopy
                             {
                                 bufferOffset = offset,

                                 // Row length is in texels, which is what a row pitch divides into.
                                 bufferRowLength = (uint)(subresource.RowPitch / bytesPerPixel),
                                 imageSubresource = new VkImageSubresourceLayers
                                                        {
                                                            aspectMask = texture.Aspect,
                                                            mipLevel = (uint)mip,
                                                            baseArrayLayer = (uint)slice,
                                                            layerCount = 1,
                                                        },
                                 imageExtent = new VkExtent3D(Math.Max(1, description.Width >> mip), Math.Max(1, description.Height >> mip),
                                                              description.Dimension == TextureDimension.Texture3D
                                                                  ? Math.Max(1, description.Depth >> mip)
                                                                  : 1),
                             };

            offset += (ulong)size;
        }

        SubmitOneShot(commandBuffer =>
                      {
                          VulkanBarriers.TransitionImage(this, commandBuffer, texture, VkImageLayout.TransferDstOptimal,
                                                         VkPipelineStageFlags2.Copy, VkAccessFlags2.TransferWrite);

                          fixed (VkBufferImageCopy* pointer = regions)
                          {
                              Api.vkCmdCopyBufferToImage(commandBuffer, staging, texture.Image, VkImageLayout.TransferDstOptimal,
                                                         (uint)regions.Length, pointer);
                          }

                          VulkanBarriers.TransitionImage(this, commandBuffer, texture, VkImageLayout.ShaderReadOnlyOptimal,
                                                         VkPipelineStageFlags2.FragmentShader, VkAccessFlags2.ShaderSampledRead);
                      });

        Api.vkDestroyBuffer(staging);
        Api.vkFreeMemory(stagingMemory);
        return texture;
    }

    /// <summary>
    /// The bytes one subresource of initial data spans. D3D11 ignores the slice pitch of a 2D texture, so callers
    /// leave it 0; the rows are what count. A 3D subresource is all of its depth slices.
    /// </summary>
    private static long SubresourceByteSize(in TextureDescription description, int mip, in SubresourceData subresource)
    {
        var height = Math.Max(1, description.Height >> mip);

        // Block-compressed formats have no per-pixel size, and their rows are rows of 4x4 blocks.
        var rows = FormatSizes.BytesPerPixel(description.Format) == 0 ? (height + 3) / 4 : height;
        var slice = Math.Max((long)subresource.SlicePitch, (long)subresource.RowPitch * rows);
        var depth = description.Dimension == TextureDimension.Texture3D ? Math.Max(1, description.Depth >> mip) : 1;
        return slice * depth;
    }

    public GpuBuffer CreateBuffer(in GpuBufferDescription description, ReadOnlySpan<byte> initialData, string? label = null)
    {
        var usage = VulkanConvert.ToVulkan(description.Usage);
        var size = (ulong)Math.Max(1, description.SizeInBytes);

        // Upload buffers hold one copy per frame in flight, so a write for this frame cannot land on memory a
        // previous frame is still reading. This is what D3D11 calls renaming and does inside Map(WriteDiscard).
        var slices = description.Memory == MemoryKind.Upload ? FramesInFlight : 1;
        var stride = AlignUp(size, BufferSliceAlignment(description.Usage));

        var buffer = CreateBufferCore(stride * (ulong)slices, usage, description.Memory, out var memory, out var mapped, out var allocatedBytes);

        if (buffer.IsNull)
        {
            ReportOutOfMemory($"buffer of {description.SizeInBytes} bytes");
            return new VulkanBuffer(this, VkBuffer.Null, VkDeviceMemory.Null, description, label);
        }

        var result = new VulkanBuffer(this, buffer, memory, description, label)
                         {
                             Mapped = mapped,
                             SliceCount = slices,
                             SliceStride = stride,
                             AllocatedBytes = allocatedBytes,
                         };

        AccountAllocation(allocatedBytes);
        Track(result);
        SetDebugName(VkObjectType.Buffer, buffer.Handle, label);

        if (!initialData.IsEmpty)
        {
            if (mapped != null)
                initialData.CopyTo(new Span<byte>(mapped, initialData.Length));
            else
                UploadBuffer(result, initialData);
        }

        return result;
    }

    /// <param name="allocatedBytes">
    /// Not counted against the memory total here: a temporary staging buffer is destroyed before anyone asks,
    /// so only callers that hand out a resource account for it.
    /// </param>
    private VkBuffer CreateBufferCore(ulong size, VkBufferUsageFlags usage, MemoryKind memory, out VkDeviceMemory deviceMemory, out void* mapped,
                                      out long allocatedBytes)
    {
        deviceMemory = VkDeviceMemory.Null;
        mapped = null;
        allocatedBytes = 0;

        if (memory != MemoryKind.DeviceLocal)
            usage |= VkBufferUsageFlags.TransferSrc | VkBufferUsageFlags.TransferDst;
        else
            usage |= VkBufferUsageFlags.TransferDst | VkBufferUsageFlags.TransferSrc;

        VkBufferCreateInfo bufferInfo = new()
                                            {
                                                size = Math.Max(1, size),
                                                usage = usage,
                                                sharingMode = VkSharingMode.Exclusive,
                                            };

        if (Api.vkCreateBuffer(&bufferInfo, null, out var buffer) != VkResult.Success)
            return VkBuffer.Null;

        Api.vkGetBufferMemoryRequirements(buffer, out var requirements);

        var properties = memory switch
                             {
                                 MemoryKind.Upload   => VkMemoryPropertyFlags.HostVisible | VkMemoryPropertyFlags.HostCoherent,
                                 MemoryKind.Readback => VkMemoryPropertyFlags.HostVisible | VkMemoryPropertyFlags.HostCoherent
                                                        | VkMemoryPropertyFlags.HostCached,
                                 _ => VkMemoryPropertyFlags.DeviceLocal,
                             };

        if (!TryAllocate(requirements, properties, out deviceMemory))
        {
            Api.vkDestroyBuffer(buffer);
            return VkBuffer.Null;
        }

        Api.vkBindBufferMemory(buffer, deviceMemory, 0).CheckResult();
        allocatedBytes = (long)requirements.size;

        if (memory != MemoryKind.DeviceLocal)
        {
            void* pointer;
            Api.vkMapMemory(deviceMemory, 0, VK_WHOLE_SIZE, VkMemoryMapFlags.None, &pointer).CheckResult();
            mapped = pointer;
        }

        return buffer;
    }

    public GpuTextureView CreateTextureView(GpuTexture texture, in TextureViewDescription description, string? label = null)
    {
        var source = (VulkanTexture)texture;

        if (source.Image.IsNull)
            return new VulkanTextureView(this, source, VkImageView.Null, description, label);

        var viewType = description.Dimension switch
                           {
                               TextureDimension.Texture1D   => description.ArraySize > 1 ? VkImageViewType.Image1DArray : VkImageViewType.Image1D,
                               TextureDimension.Texture3D   => VkImageViewType.Image3D,
                               TextureDimension.TextureCube => description.ArraySize > 6 ? VkImageViewType.ImageCubeArray : VkImageViewType.ImageCube,
                               _                            => description.ArraySize > 1 ? VkImageViewType.Image2DArray : VkImageViewType.Image2D,
                           };

        var format = description.Format == Format.Unknown ? source.VulkanFormat : VulkanConvert.ToVulkan(description.Format);

        // D3D11 samples a typeless depth buffer through a colour view - R32_Float over what it created as
        // R32_Typeless. Vulkan has neither the typeless format nor the reinterpretation: a view of a depth
        // image is a depth view, and the aspect already says so.
        if (VulkanConvert.IsDepth(source.Description.Format))
            format = source.VulkanFormat;

        VkImageViewCreateInfo viewInfo = new()
                                             {
                                                 image = source.Image,
                                                 viewType = viewType,
                                                 format = format,
                                                 subresourceRange = new VkImageSubresourceRange
                                                                        {
                                                                            aspectMask = source.Aspect,
                                                                            baseMipLevel = (uint)description.FirstMip,
                                                                            levelCount = description.MipCount == 0
                                                                                             ? VK_REMAINING_MIP_LEVELS
                                                                                             : (uint)description.MipCount,
                                                                            baseArrayLayer = (uint)description.FirstArraySlice,
                                                                            layerCount = description.Dimension == TextureDimension.Texture3D
                                                                                             ? 1
                                                                                             : (uint)Math.Max(1, description.ArraySize),
                                                                        },
                                             };

        Api.vkCreateImageView(&viewInfo, null, out var view).CheckResult();
        SetDebugName(VkObjectType.ImageView, view.Handle, label);
        return Track(new VulkanTextureView(this, source, view, description, label));
    }

    public GpuSampler CreateSampler(in SamplerDescription description, string? label = null)
    {
        VkSamplerCreateInfo samplerInfo = new()
                                              {
                                                  magFilter = VulkanConvert.ToVulkan(description.MagFilter),
                                                  minFilter = VulkanConvert.ToVulkan(description.MinFilter),
                                                  mipmapMode = description.MipFilter == FilterMode.Linear
                                                                   ? VkSamplerMipmapMode.Linear
                                                                   : VkSamplerMipmapMode.Nearest,
                                                  addressModeU = VulkanConvert.ToVulkan(description.AddressU),
                                                  addressModeV = VulkanConvert.ToVulkan(description.AddressV),
                                                  addressModeW = VulkanConvert.ToVulkan(description.AddressW),
                                                  // A portability driver may not support a bias at all, and then rejects any but zero.
                                                  mipLodBias = _supportsMipLodBias ? description.MipLodBias : 0f,
                                                  anisotropyEnable = description.MaxAnisotropy > 1,
                                                  maxAnisotropy = Math.Clamp(description.MaxAnisotropy, 1, (int)_limits.maxSamplerAnisotropy),
                                                  compareEnable = description.Compare != null,
                                                  compareOp = VulkanConvert.ToVulkan(description.Compare ?? CompareFunction.Never),
                                                  minLod = description.MinLod,
                                                  maxLod = description.MaxLod <= 0 ? VK_LOD_CLAMP_NONE : description.MaxLod,
                                                  borderColor = VkBorderColor.FloatTransparentBlack,
                                              };

        Api.vkCreateSampler(&samplerInfo, null, out var sampler).CheckResult();
        SetDebugName(VkObjectType.Sampler, sampler.Handle, label);
        return Track(new VulkanSampler(this, sampler, description, label));
    }

    public GpuQuery? CreateQuery(GpuQueryKind kind, string? label = null)
    {
        if (!_limits.timestampComputeAndGraphics || _limits.timestampPeriod <= 0)
            return null;

        // Vulkan has no disjoint query: the tick rate is a device constant, so there is nothing to record.
        if (kind == GpuQueryKind.TimestampDisjoint)
            return Track(new VulkanQuery(this, VkQueryPool.Null, kind, label));

        VkQueryPoolCreateInfo poolInfo = new()
                                             {
                                                 queryType = VkQueryType.Timestamp,
                                                 queryCount = 1,
                                             };

        Api.vkCreateQueryPool(&poolInfo, null, out var pool).CheckResult();
        SetDebugName(VkObjectType.QueryPool, pool.Handle, label);
        return Track(new VulkanQuery(this, pool, kind, label));
    }

    public bool TryGetQueryResult(GpuQuery query, out GpuQueryResult result)
    {
        result = default;

        // Until its frame has retired, the query may still hold the result of an earlier write: the reset
        // that precedes the new one only happens on the GPU.
        if (query is not VulkanQuery vulkanQuery
            || vulkanQuery.WrittenInFrameSerial == 0
            || vulkanQuery.WrittenInFrameSerial > _completedFrameSerial)
            return false;

        if (query.Kind == GpuQueryKind.TimestampDisjoint)
        {
            result = new GpuQueryResult(0, (ulong)Math.Round(1e9 / _limits.timestampPeriod), false);
            return true;
        }

        ulong ticks;
        if (Api.vkGetQueryPoolResults(vulkanQuery.Pool, 0, 1, sizeof(ulong), &ticks, sizeof(ulong), VkQueryResultFlags.Bit64)
            != VkResult.Success)
            return false;

        result = new GpuQueryResult(ticks, 0, false);
        return true;
    }

    public GpuShader CreateShader(ShaderStage stage, ReadOnlySpan<byte> code, string entryPoint, ReadOnlySpan<ShaderBinding> bindings = default,
                                  string? label = null)
    {
        // A geometry module is invalid without the feature, and the pipelines leave the stage out anyway.
        if (stage == ShaderStage.Geometry && !_supportsGeometryShader)
            return Track(new VulkanShader(this, VkShaderModule.Null, stage, bindings.ToArray(), label));

        fixed (byte* pointer = code)
        {
            VkShaderModuleCreateInfo moduleInfo = new()
                                                      {
                                                          codeSize = (nuint)code.Length,
                                                          pCode = (uint*)pointer,
                                                      };

            Api.vkCreateShaderModule(&moduleInfo, null, out var module).CheckResult();
            SetDebugName(VkObjectType.ShaderModule, module.Handle, label);
            return Track(new VulkanShader(this, module, stage, bindings.ToArray(), label));
        }
    }
    #endregion

    #region pipelines
    public GpuSwapchain? CreateSwapchain(in SwapchainDescription description, in SurfaceTarget target, string? label = null)
    {
        if (!_supportsSwapchain || target.CreateVulkanSurface == null)
        {
            GraphicsLog.Error?.Invoke("This device cannot present, or the window did not provide a Vulkan surface.");
            return null;
        }

        var surface = new VkSurfaceKHR((ulong)target.CreateVulkanSurface(_instance.Handle));

        if (surface.IsNull)
        {
            GraphicsLog.Error?.Invoke("The window could not create a Vulkan surface.");
            return null;
        }

        InstanceApi.vkGetPhysicalDeviceSurfaceSupportKHR(PhysicalDevice, _queueFamilyIndex, surface, out var supported);

        if (!supported)
        {
            // Every driver TiXL targets presents from its graphics queue; a device that does not would need
            // a second queue and a transfer of ownership per frame.
            GraphicsLog.Error?.Invoke("The graphics queue of this GPU cannot present to the window.");
            InstanceApi.vkDestroySurfaceKHR(surface);
            return null;
        }

        return Track(new VulkanSwapchain(this, surface, description, label));
    }

    public GpuPipeline? GetOrCreatePipeline(in GraphicsPipelineDescription description)
    {
        lock (_pipelines)
        {
            if (_pipelines.TryGetValue(description, out var cached))
                return cached;

            // TIXL_LOG_PIPELINES=1: the state each pipeline is built with, for when a draw renders wrong but valid.
            if (_logPipelines)
                LogPipeline(description);

            // A failure is cached too, so a pipeline the device cannot build is tried and reported once.
            VulkanPipeline? pipeline = null;
            try
            {
                if (CanRenderInto(description))
                    pipeline = VulkanPipelineFactory.CreateGraphics(this, description);
            }
            catch (VkException e)
            {
                GraphicsLog.Error?.Invoke($"Can't create a graphics pipeline{DescribeGeometryStage(description)}; its draws are skipped. {e.Message}");
            }

            _pipelines[description] = pipeline;
            return pipeline;
        }
    }

    /** The targets of such a pipeline were refused at creation, so its draws are skipped anyway. Building it is invalid usage. */
    private bool CanRenderInto(in GraphicsPipelineDescription description)
    {
        for (var i = 0; i < description.RenderTargetCount; i++)
        {
            var format = description.RenderTargetFormats[i];
            if (!Supports(format, TextureUsage.RenderTarget))
            {
                GraphicsLog.WarnOnce($"Can't render into {format} on this GPU; draws into it are skipped.");
                return false;
            }
        }

        var depthFormat = description.DepthStencilFormat;
        if (depthFormat != Format.Unknown && !Supports(depthFormat, TextureUsage.DepthStencil))
        {
            GraphicsLog.WarnOnce($"Can't use {depthFormat} as a depth buffer on this GPU; draws into it are skipped.");
            return false;
        }

        return true;
    }

    public GpuPipeline? GetOrCreatePipeline(in ComputePipelineDescription description)
    {
        lock (_computePipelines)
        {
            if (_computePipelines.TryGetValue(description, out var cached))
                return cached;

            VulkanPipeline? pipeline = null;
            try
            {
                pipeline = VulkanPipelineFactory.CreateCompute(this, description);
            }
            catch (VkException e)
            {
                GraphicsLog.Error?.Invoke($"Can't create a compute pipeline; its dispatches are skipped. {e.Message}");
            }

            _computePipelines[description] = pipeline;
            return pipeline;
        }
    }

    private static void LogPipeline(in GraphicsPipelineDescription description)
    {
        var text = new System.Text.StringBuilder();
        text.Append("[pipeline] vs=").Append(description.VertexShader?.Label)
            .Append(" ps=").Append(description.PixelShader?.Label)
            .Append(" gs=").Append(description.GeometryShader?.Label)
            .Append(" topology=").Append(description.Topology)
            .Append(" samples=").Append(description.Samples.Count)
            .Append(" depth=").Append(description.DepthStencilFormat);

        for (var i = 0; i < description.RenderTargetCount; i++)
        {
            var blend = description.Blend[i];
            text.Append(" | rt").Append(i).Append('=').Append(description.RenderTargetFormats[i])
                .Append(" blend=").Append(blend.Enabled)
                .Append(' ').Append(blend.SourceColor).Append('/').Append(blend.DestinationColor)
                .Append(" mask=").Append(blend.WriteMask);
        }

        GraphicsLog.Debug?.Invoke(text.ToString());
    }

    private static readonly bool _logPipelines = Environment.GetEnvironmentVariable("TIXL_LOG_PIPELINES") == "1";

    private string DescribeGeometryStage(in GraphicsPipelineDescription description)
        => description.GeometryShader != null && !_supportsGeometryShader ? " (it uses a geometry shader, which this GPU lacks)" : string.Empty;

    /** Whether one indirect command can carry several draws, each with its own first instance. */
    internal bool SupportsMultiDrawIndirect { get; private set; }

    internal uint MaxDrawIndirectCount => _limits.maxDrawIndirectCount;

    public bool Supports(Topology topology)
    {
        // Triangle fans are optional in Vulkan and missing on some drivers; everything else is core.
        return topology != Topology.TriangleFan || _limits.maxDrawIndirectCount > 0;
    }

    public bool Supports(Format format, TextureUsage usage)
    {
        var vulkanFormat = VulkanConvert.FindVulkanFormat(format);

        if (vulkanFormat == VkFormat.Undefined)
            return false;

        InstanceApi.vkGetPhysicalDeviceFormatProperties(PhysicalDevice, vulkanFormat, out var properties);
        var features = properties.optimalTilingFeatures;

        if ((usage & TextureUsage.Sampled) != 0 && (features & VkFormatFeatureFlags.SampledImage) == 0)
            return false;

        if ((usage & TextureUsage.RenderTarget) != 0 && (features & VkFormatFeatureFlags.ColorAttachment) == 0)
            return false;

        if ((usage & TextureUsage.DepthStencil) != 0 && (features & VkFormatFeatureFlags.DepthStencilAttachment) == 0)
            return false;

        if ((usage & TextureUsage.Storage) != 0 && (features & VkFormatFeatureFlags.StorageImage) == 0)
            return false;

        return true;
    }
    #endregion

    #region frames
    public ICommandList BeginFrame() => BeginFrameCore(continueRecording: false);

    /// <param name="continueRecording">
    /// Keeps the targets, pipeline and bindings the command list collected, for a frame that was submitted
    /// mid-way and goes on — the caller still believes that state is applied.
    /// </param>
    private VulkanCommandList BeginFrameCore(bool continueRecording)
    {
        ref var frame = ref _frames[_frameIndex];

        var fence = frame.Fence;
        Api.vkWaitForFences(1, &fence, true, ulong.MaxValue).CheckResult();
        Api.vkResetFences(1, &fence).CheckResult();

        // One queue retires its submissions in order, so everything up to this slot's last frame is done.
        _completedFrameSerial = Math.Max(_completedFrameSerial, frame.Serial);
        frame.Serial = ++_lastStartedFrameSerial;

        // Everything disposed while this slot's work was in flight is now unreferenced.
        RunRetired(ref frame);

        lock (_frames)
        {
            _lastStartedFrameIndex = _frameIndex;
        }

        Api.vkResetCommandPool(frame.Pool, VkCommandPoolResetFlags.None).CheckResult();

        foreach (var pool in frame.DescriptorPools)
        {
            Api.vkResetDescriptorPool(pool, VkDescriptorPoolResetFlags.None).CheckResult();
        }

        frame.ActiveDescriptorPool = 0;

        VkCommandBufferBeginInfo beginInfo = new() { flags = VkCommandBufferUsageFlags.OneTimeSubmit };
        Api.vkBeginCommandBuffer(frame.CommandBuffer, &beginInfo).CheckResult();

        if (continueRecording)
        {
            _commands.Continue(frame.CommandBuffer, _frameIndex);
        }
        else
        {
            _commands.Begin(frame.CommandBuffer, _frameIndex);
        }

        _frameActive = true;
        return _commands;
    }

    public void WaitForGpu() => FlushAndWait();

    public void EndFrame(ICommandList commands)
    {
        if (!_frameActive)
            return;

        _commands.End();
        ref var frame = ref _frames[_frameIndex];
        Api.vkEndCommandBuffer(frame.CommandBuffer).CheckResult();

        var commandBuffer = frame.CommandBuffer;

        // Every swapchain that acquired this frame signalled its own semaphore, and each has to be waited on
        // before anything draws into its image.
        var waitSemaphores = stackalloc VkSemaphore[Math.Max(1, _acquiredSwapchains.Count)];
        var waitStages = stackalloc VkPipelineStageFlags[Math.Max(1, _acquiredSwapchains.Count)];
        var waitCount = 0;

        foreach (var swapchain in _acquiredSwapchains)
        {
            if (swapchain.AcquireSemaphore.IsNull)
                continue;

            waitSemaphores[waitCount] = swapchain.AcquireSemaphore;
            waitStages[waitCount] = (VkPipelineStageFlags)AcquireWaitStage;
            waitCount++;
        }

        // One signal per swapchain being presented, each belonging to the image it will present.
        var signalSemaphores = stackalloc VkSemaphore[Math.Max(1, _pendingPresents.Count)];

        for (var i = 0; i < _pendingPresents.Count; i++)
        {
            signalSemaphores[i] = _pendingPresents[i].RenderFinishedSemaphore;
        }

        VkSubmitInfo submitInfo = new()
                                      {
                                          commandBufferCount = 1,
                                          pCommandBuffers = &commandBuffer,
                                      };

        // Only a frame that acquired a swapchain image has anything to wait for.
        if (waitCount > 0)
        {
            submitInfo.waitSemaphoreCount = (uint)waitCount;
            submitInfo.pWaitSemaphores = waitSemaphores;
            submitInfo.pWaitDstStageMask = waitStages;
        }

        if (_pendingPresents.Count > 0)
        {
            submitInfo.signalSemaphoreCount = (uint)_pendingPresents.Count;
            submitInfo.pSignalSemaphores = signalSemaphores;
        }

        lock (_queueLock)
        {
            Api.vkQueueSubmit(_queue, 1, &submitInfo, frame.Fence).CheckResult();

            foreach (var swapchain in _pendingPresents)
            {
                swapchain.PresentNow(_queue, swapchain.RenderFinishedSemaphore);
            }
        }

        _pendingPresents.Clear();
        _acquiredSwapchains.Clear();
        _frameActive = false;
        _frameIndex = (_frameIndex + 1) % FramesInFlight;
    }

    /// <summary>
    /// Blocks until the slot the next frame records into has finished on the GPU. <see cref="BeginFrame"/> waits for
    /// the same fence; waiting early just moves the block to the top of the frame loop.
    /// </summary>
    internal void WaitForRecordingSlot()
    {
        if (_frameActive)
            return;

        var fence = _frames[_frameIndex].Fence;
        Api.vkWaitForFences(1, &fence, true, ulong.MaxValue).CheckResult();
    }

    /// <summary>Waiting for the device uses its queue, which a loader thread may be submitting to.</summary>
    internal void WaitForDeviceIdle()
    {
        lock (_queueLock)
        {
            Api.vkDeviceWaitIdle();
        }
    }

    internal void RegisterAcquiredSwapchain(VulkanSwapchain swapchain)
    {
        if (!_acquiredSwapchains.Contains(swapchain))
            _acquiredSwapchains.Add(swapchain);
    }

    internal void QueuePresent(VulkanSwapchain swapchain)
    {
        if (!_pendingPresents.Contains(swapchain))
            _pendingPresents.Add(swapchain);
    }

    /// <summary>Puts a back buffer into the layout the window system expects, inside the frame's commands.</summary>
    internal void TransitionToPresent(VulkanTexture texture)
    {
        if (!_frameActive)
            return;

        _commands.TransitionToPresent(texture);
    }

    /// <summary>Which frame slot is being recorded. Upload buffers use it to pick the copy they may write.</summary>
    internal int CurrentFrameIndex => _frameIndex;

    internal long RecordingFrameSerial => _frames[_frameIndex].Serial;

    internal bool IsFrameActive => _frameActive;

    /// <summary>
    /// Hands work to the slot of the last started frame: by the time that slot comes round again its fence
    /// has been waited on, so nothing the GPU could still be reading is freed. Between frames that is the frame just
    /// submitted, not the slot recorded next, whose fence says nothing about it.
    /// </summary>
    internal void Retire(Action<VkDeviceApi> release)
    {
        lock (_frames)
        {
            // A finalizer can still run after the device is gone; the process is exiting then anyway.
            if (_deviceDestroyed)
                return;

            _frames[_lastStartedFrameIndex].Retired.Add(release);
        }
    }

    /// <summary>
    /// Records a resource as alive until it is released, so <see cref="Dispose"/> can destroy what nobody did.
    /// A device's objects have to be gone before the device is; under D3D11, exiting the process was enough.
    /// Weak, so a resource nobody references any more can still be collected and released by its finalizer.
    /// </summary>
    private T Track<T>(T resource) where T : GpuResource
    {
        _liveResources.AddOrUpdate(resource, _trackedMarker);
        return resource;
    }

    /// <summary>Walks the table, so it is meant for diagnostics, not per-frame code.</summary>
    public int LiveResourceCount
    {
        get
        {
            var count = 0;
            foreach (var _ in (IEnumerable<KeyValuePair<GpuResource, object>>)_liveResources)
            {
                count++;
            }

            return count;
        }
    }

    /// <summary>Called by a resource as it is released.</summary>
    internal void Untrack(GpuResource resource)
    {
        _liveResources.Remove(resource);
    }

    /// <summary>
    /// Called on the finalizer thread for a resource that was dropped without being disposed. Its native
    /// objects then go through the retirement queue as a dispose would. False once the device is gone.
    /// </summary>
    internal bool ReleaseOrphan(GpuResource resource)
    {
        if (_deviceDestroyed)
            return false;

        var count = Interlocked.Increment(ref _orphanCount);
        GraphicsLog.Debug?.Invoke($"Released undisposed {resource.GetType().Name} {DescribeOrphan(resource)} ({count} so far)");
        return true;
    }

    /// <summary>Labels are mostly empty, so the shape is what tells which operator dropped it.</summary>
    private static string DescribeOrphan(GpuResource resource)
    {
        var texture = resource switch
                          {
                              GpuTextureView view => view.Texture,
                              GpuTexture t        => t,
                              _                   => null,
                          };

        var label = !string.IsNullOrEmpty(resource.Label) ? resource.Label : texture?.Label;
        var shape = texture != null
                        ? $"{texture.Description.Width}x{texture.Description.Height} {texture.Description.Format}"
                        : resource is GpuBuffer buffer
                            ? $"{buffer.Description.SizeInBytes} bytes"
                            : string.Empty;

        return string.IsNullOrEmpty(label) ? shape : $"'{label}' {shape}";
    }

    /// <summary>
    /// The GC cannot see GPU memory, so a few small wrappers holding gigabytes of textures would never prompt
    /// a collection. Reporting the bytes as pressure lets dropped resources be finalized when VRAM fills up.
    /// </summary>
    private void AccountAllocation(long bytes)
    {
        if (bytes <= 0)
            return;

        Interlocked.Add(ref _allocatedBytes, bytes);
        GC.AddMemoryPressure(bytes);
    }

    internal void AccountRelease(long bytes)
    {
        if (bytes <= 0)
            return;

        Interlocked.Add(ref _allocatedBytes, -bytes);
        GC.RemoveMemoryPressure(bytes);
    }

    /// <summary>
    /// Releases every resource still alive, swapchains first because they wait for the device themselves, and
    /// logs what they were: a long-lived cache is expected here, a growing list is a leak.
    /// </summary>
    private void ReleaseSurvivors()
    {
        // Resources that are already unreachable must be queued now: finalized after the device is gone, they
        // could no longer be destroyed.
        GC.Collect();
        GC.WaitForPendingFinalizers();

        var survivorList = new List<GpuResource>();
        foreach (var (resource, _) in (IEnumerable<KeyValuePair<GpuResource, object>>)_liveResources)
        {
            survivorList.Add(resource);
        }

        var survivors = survivorList.ToArray();

        if (survivors.Length == 0)
            return;

        Array.Sort(survivors, (a, b) => (a is GpuSwapchain ? 0 : 1).CompareTo(b is GpuSwapchain ? 0 : 1));

        var counts = new SortedDictionary<string, int>();
        foreach (var survivor in survivors)
        {
            var kind = survivor.GetType().Name;
            counts[kind] = counts.GetValueOrDefault(kind) + 1;
            survivor.Dispose();
        }

        GraphicsLog.Debug?.Invoke($"Released {survivors.Length} resources still alive at shutdown: "
                                  + string.Join(", ", counts.Select(pair => $"{pair.Value} {pair.Key}")));
    }

    private void RunRetired(ref FrameSlot frame)
    {
        List<Action<VkDeviceApi>> retired;

        lock (_frames)
        {
            if (frame.Retired.Count == 0)
                return;

            retired = [..frame.Retired];
            frame.Retired.Clear();
        }

        foreach (var release in retired)
        {
            release(Api);
        }
    }

    /// <summary>Submits whatever is recorded and blocks. The blocking map and readback paths need it.</summary>
    /// <param name="continueFrame">
    /// False when the caller opened the frame only for this work, so no one records into it afterwards.
    /// </param>
    internal void FlushAndWait(bool continueFrame = true)
    {
        if (_frameActive)
        {
            var current = _frameIndex;
            EndFrame(_commands);

            var fence = _frames[current].Fence;
            Api.vkWaitForFences(1, &fence, true, ulong.MaxValue).CheckResult();

            // The queue retires in order, so this frame and every earlier one are done; their queries can be read now.
            _completedFrameSerial = Math.Max(_completedFrameSerial, _frames[current].Serial);

            // D3D11's flush submits and the frame goes on. The caller keeps recording into the command list it
            // holds, so it has to be recording again, into the next slot, with its state intact.
            if (continueFrame)
                BeginFrameCore(continueRecording: true);
        }
        else
        {
            lock (_queueLock)
            {
                Api.vkQueueWaitIdle(_queue).CheckResult();
            }
        }
    }
    #endregion

    #region mapping and readback
    public MappedMemory MapForRead(GpuResource resource, int subresource)
    {
        // D3D11's Map(Read) waits for the GPU, and the operators that use it are written around that stall.
        FlushAndWait();

        switch (resource)
        {
            case VulkanBuffer buffer when buffer.Mapped != null:
                return new MappedMemory(buffer.Mapped, buffer.Description.SizeInBytes, buffer.Description.SizeInBytes,
                                        buffer.Description.SizeInBytes);

            case VulkanTexture texture when texture.Mapped != null:
            {
                var rowPitch = texture.Description.Width * FormatSizes.BytesPerPixel(texture.Description.Format);
                var size = SizeOf(texture.Description);
                return new MappedMemory(texture.Mapped, rowPitch, (int)size, (int)size);
            }

            default:
                GraphicsLog.WarnOnce("Only resources created with readback or upload memory can be mapped.");
                return default;
        }
    }

    public void Unmap(GpuResource resource, int subresource)
    {
        // Host-visible memory stays mapped for the resource's lifetime; only a write the command list deferred is left.
        _commands.Unmap(resource, subresource);
    }

    public Task<ReadbackResult> ReadbackAsync(GpuTexture texture, int mipLevel, int arraySlice, CancellationToken cancellation = default)
    {
        if (texture is not VulkanTexture source || source.Image.IsNull)
            return Task.FromResult(new ReadbackResult(ReadOnlyMemory<byte>.Empty, 0, 0, null));

        var description = texture.Description with { Memory = MemoryKind.Readback, Usage = TextureUsage.CopyDestination };
        using var staging = (VulkanTexture)CreateTexture(description, ReadOnlySpan<byte>.Empty, "readback");

        if (staging.Mapped == null)
            return Task.FromResult(new ReadbackResult(ReadOnlyMemory<byte>.Empty, 0, 0, null));

        var frameWasActive = _frameActive;
        var commands = frameWasActive ? _commands : (VulkanCommandList)BeginFrame();
        commands.CopyTexture(source, staging);
        FlushAndWait(continueFrame: frameWasActive);

        var size = (int)SizeOf(description);
        var bytes = new byte[size];
        new Span<byte>(staging.Mapped, size).CopyTo(bytes);

        // Completed, not pending: the copy is already done. Vulkan could signal a fence instead and let the
        // caller carry on, which is what this turns into once a frame graph decides when to wait.
        return Task.FromResult(new ReadbackResult(bytes, description.Width * FormatSizes.BytesPerPixel(description.Format), size, null));
    }

    public Task<ReadbackResult> ReadbackAsync(GpuBuffer buffer, CancellationToken cancellation = default)
    {
        if (buffer is not VulkanBuffer source)
            return Task.FromResult(new ReadbackResult(ReadOnlyMemory<byte>.Empty, 0, 0, null));

        var description = buffer.Description with { Memory = MemoryKind.Readback, Usage = BufferUsage.CopyDestination };
        using var staging = (VulkanBuffer)CreateBuffer(description, ReadOnlySpan<byte>.Empty, "readback");

        if (staging.Mapped == null)
            return Task.FromResult(new ReadbackResult(ReadOnlyMemory<byte>.Empty, 0, 0, null));

        var frameWasActive = _frameActive;
        var commands = frameWasActive ? _commands : (VulkanCommandList)BeginFrame();
        commands.CopyBuffer(source, 0, staging, 0, buffer.Description.SizeInBytes);
        FlushAndWait(continueFrame: frameWasActive);

        var bytes = new byte[buffer.Description.SizeInBytes];
        new Span<byte>(staging.Mapped, bytes.Length).CopyTo(bytes);

        return Task.FromResult(new ReadbackResult(bytes, bytes.Length, bytes.Length, null));
    }
    #endregion

    #region memory
    public MemoryReport QueryMemory()
    {
        var resourceBytes = Interlocked.Read(ref _allocatedBytes);

        if (!_supportsMemoryBudget)
            return new MemoryReport(0, resourceBytes, resourceBytes);

        VkPhysicalDeviceMemoryBudgetPropertiesEXT budget = new();
        VkPhysicalDeviceMemoryProperties2 properties = new() { pNext = &budget };
        InstanceApi.vkGetPhysicalDeviceMemoryProperties2(PhysicalDevice, &properties);

        long budgetBytes = 0;
        long usedBytes = 0;

        for (var heap = 0; heap < properties.memoryProperties.memoryHeapCount; heap++)
        {
            if ((properties.memoryProperties.memoryHeaps[heap].flags & VkMemoryHeapFlags.DeviceLocal) == 0)
                continue;

            budgetBytes += (long)budget.heapBudget[heap];
            usedBytes += (long)budget.heapUsage[heap];
        }

        var report = new MemoryReport(budgetBytes, usedBytes, resourceBytes);

        if (report.Pressure > MemoryPressureThreshold)
            MemoryPressure?.Invoke(report);

        return report;
    }

    public event Action<MemoryReport>? MemoryPressure;

    private void ReportOutOfMemory(string what)
    {
        var report = QueryMemory();
        GraphicsLog.Error?.Invoke($"Out of GPU memory creating {what} ({report.UsedBytes >> 20} MB of {report.BudgetBytes >> 20} MB used).");
        MemoryPressure?.Invoke(report);
    }

    private bool TryAllocate(in VkMemoryRequirements requirements, VkMemoryPropertyFlags properties, out VkDeviceMemory memory)
    {
        memory = VkDeviceMemory.Null;

        if (TryFindMemoryType(requirements.memoryTypeBits, properties, VkMemoryPropertyFlags.None, out var typeIndex)
            && TryAllocateFromType(requirements.size, typeIndex, out memory))
        {
            return true;
        }

        // A device-local allocation that does not fit - the heap is full, or the device has no such type - can
        // still live in host memory: slower, but the alternative is a black frame. D3D11 did this silently.
        if ((properties & VkMemoryPropertyFlags.DeviceLocal) == 0)
            return false;

        const VkMemoryPropertyFlags hostFlags = VkMemoryPropertyFlags.HostVisible | VkMemoryPropertyFlags.HostCoherent;

        // A type outside the full heap first; a device-local host-visible type sits in the heap that just ran out.
        if (!TryFindMemoryType(requirements.memoryTypeBits, hostFlags, VkMemoryPropertyFlags.DeviceLocal, out typeIndex)
            && !TryFindMemoryType(requirements.memoryTypeBits, hostFlags, VkMemoryPropertyFlags.None, out typeIndex))
        {
            return false;
        }

        if (!TryAllocateFromType(requirements.size, typeIndex, out memory))
            return false;

        var report = QueryMemory();
        GraphicsLog.Warning?.Invoke($"Spilled a {requirements.size >> 10} KB device-local allocation to host memory "
                                    + $"({report.UsedBytes >> 20} MB of {report.BudgetBytes >> 20} MB used); the GPU heap is full.");
        return true;
    }

    private bool TryAllocateFromType(ulong size, uint typeIndex, out VkDeviceMemory memory)
    {
        VkMemoryAllocateInfo allocateInfo = new()
                                                {
                                                    allocationSize = size,
                                                    memoryTypeIndex = typeIndex,
                                                };

        // One allocation per resource. Drivers cap the number of allocations (often 4096), so a sub-allocator
        // has to come before a scene with thousands of textures.
        return Api.vkAllocateMemory(&allocateInfo, null, out memory) == VkResult.Success;
    }

    private bool TryFindMemoryType(uint typeBits, VkMemoryPropertyFlags required, VkMemoryPropertyFlags excluded, out uint typeIndex)
    {
        InstanceApi.vkGetPhysicalDeviceMemoryProperties(PhysicalDevice, out var properties);

        for (var index = 0; index < properties.memoryTypeCount; index++)
        {
            if ((typeBits & (1u << index)) == 0)
                continue;

            var flags = properties.memoryTypes[index].propertyFlags;

            if ((flags & required) != required || (flags & excluded) != 0)
                continue;

            typeIndex = (uint)index;
            return true;
        }

        typeIndex = 0;
        return false;
    }

    private ulong BufferSliceAlignment(BufferUsage usage)
    {
        var alignment = 16ul;

        if ((usage & BufferUsage.Constant) != 0)
            alignment = Math.Max(alignment, _limits.minUniformBufferOffsetAlignment);

        if ((usage & (BufferUsage.Structured | BufferUsage.Storage)) != 0)
            alignment = Math.Max(alignment, _limits.minStorageBufferOffsetAlignment);

        return alignment;
    }

    private static ulong AlignUp(ulong value, ulong alignment) => (value + alignment - 1) / alignment * alignment;

    internal static ulong SizeOf(in TextureDescription description)
    {
        var bytesPerPixel = FormatSizes.BytesPerPixel(description.Format);

        if (bytesPerPixel == 0)
            bytesPerPixel = 4;

        return (ulong)(Math.Max(1, description.Width) * Math.Max(1, description.Height) * Math.Max(1, description.Depth == 0 ? 1 : description.Depth)
                       * bytesPerPixel);
    }

    private const float MemoryPressureThreshold = 0.9f;
    #endregion

    #region uploads
    /// <summary>
    /// Uploads through a one-shot command buffer of its own, so a texture can be created on a loader thread
    /// while the main thread is recording a frame.
    /// </summary>
    private void UploadTexture(VulkanTexture texture, ReadOnlySpan<byte> data)
    {
        var staging = CreateBufferCore((ulong)data.Length, VkBufferUsageFlags.TransferSrc, MemoryKind.Upload, out var stagingMemory, out var mapped, out _);

        if (staging.IsNull)
        {
            ReportOutOfMemory($"upload of {data.Length} bytes");
            return;
        }

        data.CopyTo(new Span<byte>(mapped, data.Length));

        SubmitOneShot(commandBuffer =>
                      {
                          VulkanBarriers.TransitionImage(this, commandBuffer, texture, VkImageLayout.TransferDstOptimal,
                                                         VkPipelineStageFlags2.Copy, VkAccessFlags2.TransferWrite);

                          VkBufferImageCopy region = new()
                                                         {
                                                             imageSubresource = new VkImageSubresourceLayers
                                                                                    {
                                                                                        aspectMask = texture.Aspect,
                                                                                        mipLevel = 0,
                                                                                        baseArrayLayer = 0,
                                                                                        layerCount = 1,
                                                                                    },
                                                             imageExtent = new VkExtent3D(Math.Max(1, texture.Description.Width),
                                                                                          Math.Max(1, texture.Description.Height),
                                                                                          texture.Description.Dimension == TextureDimension.Texture3D
                                                                                              ? Math.Max(1, texture.Description.Depth)
                                                                                              : 1),
                                                         };

                          Api.vkCmdCopyBufferToImage(commandBuffer, staging, texture.Image, VkImageLayout.TransferDstOptimal, 1, &region);

                          VulkanBarriers.TransitionImage(this, commandBuffer, texture, VkImageLayout.ShaderReadOnlyOptimal,
                                                         VkPipelineStageFlags2.FragmentShader, VkAccessFlags2.ShaderSampledRead);
                      });

        Api.vkDestroyBuffer(staging);
        Api.vkFreeMemory(stagingMemory);
    }

    private void UploadBuffer(VulkanBuffer buffer, ReadOnlySpan<byte> data)
    {
        var staging = CreateBufferCore((ulong)data.Length, VkBufferUsageFlags.TransferSrc, MemoryKind.Upload, out var stagingMemory, out var mapped, out _);

        if (staging.IsNull)
        {
            ReportOutOfMemory($"upload of {data.Length} bytes");
            return;
        }

        data.CopyTo(new Span<byte>(mapped, data.Length));

        var length = (ulong)data.Length;
        SubmitOneShot(commandBuffer =>
                      {
                          VkBufferCopy region = new() { size = length };
                          Api.vkCmdCopyBuffer(commandBuffer, staging, buffer.Buffer, 1, &region);
                      });

        Api.vkDestroyBuffer(staging);
        Api.vkFreeMemory(stagingMemory);
    }

    internal void SubmitOneShot(Action<VkCommandBuffer> record)
    {
        VkCommandPoolCreateInfo poolInfo = new()
                                               {
                                                   flags = VkCommandPoolCreateFlags.Transient,
                                                   queueFamilyIndex = _queueFamilyIndex,
                                               };

        Api.vkCreateCommandPool(&poolInfo, null, out var pool).CheckResult();
        Api.vkAllocateCommandBuffer(pool, out var commandBuffer).CheckResult();

        VkCommandBufferBeginInfo beginInfo = new() { flags = VkCommandBufferUsageFlags.OneTimeSubmit };
        Api.vkBeginCommandBuffer(commandBuffer, &beginInfo).CheckResult();
        record(commandBuffer);
        Api.vkEndCommandBuffer(commandBuffer).CheckResult();

        VkSubmitInfo submitInfo = new() { commandBufferCount = 1, pCommandBuffers = &commandBuffer };

        // Resource creation is allowed on any thread, but a queue may only be used by one at a time.
        lock (_queueLock)
        {
            Api.vkQueueSubmit(_queue, 1, &submitInfo, VkFence.Null).CheckResult();
            Api.vkQueueWaitIdle(_queue).CheckResult();
        }

        Api.vkDestroyCommandPool(pool);
    }
    #endregion

    /// <summary>Created on first use: a draw can only need them once a pipeline exists.</summary>
    internal VulkanNullResources NullResources => _nullResources ??= new VulkanNullResources(this);

    #region imgui textures
    internal ulong RegisterImGuiTexture(VulkanTextureView view)
    {
        lock (_imGuiTextures)
        {
            var id = ++_nextImGuiTextureId;
            _imGuiTextures[id] = new WeakReference<VulkanTextureView>(view);
            return id;
        }
    }

    internal void UnregisterImGuiTexture(ulong id)
    {
        lock (_imGuiTextures)
        {
            _imGuiTextures.Remove(id);
        }
    }

    /// <summary>Null for a view that died between building the draw list and drawing it, which draws nothing.</summary>
    public bool TryResolveImGuiTexture(ulong id, out object? view)
    {
        lock (_imGuiTextures)
        {
            if (_imGuiTextures.TryGetValue(id, out var reference) && reference.TryGetTarget(out var result))
            {
                view = result;
                return true;
            }

            view = null;
            return false;
        }
    }
    #endregion

    internal void SetDebugName(VkObjectType type, ulong handle, string? name)
    {
        if (name == null || !_debugNamesAvailable)
            return;

        var bytes = System.Text.Encoding.UTF8.GetBytes(name + '\0');

        fixed (byte* pointer = bytes)
        {
            VkDebugUtilsObjectNameInfoEXT nameInfo = new()
                                                         {
                                                             objectType = type,
                                                             objectHandle = handle,
                                                             pObjectName = pointer,
                                                         };

            InstanceApi.vkSetDebugUtilsObjectNameEXT(_device, &nameInfo);
        }
    }

    /// <summary>
    /// How many validation errors this process has seen. Zero is the only acceptable value in a test; a
    /// backend that renders the right picture while validation complains is a backend that breaks on the
    /// next driver.
    /// </summary>
    public static int ValidationErrorCount => _validationErrorCount;

    [System.Runtime.InteropServices.UnmanagedCallersOnly]
    private static uint OnDebugMessage(VkDebugUtilsMessageSeverityFlagsEXT severity, VkDebugUtilsMessageTypeFlagsEXT types,
                                       VkDebugUtilsMessengerCallbackDataEXT* callbackData, void* userData)
    {
        var isError = (severity & VkDebugUtilsMessageSeverityFlagsEXT.Error) != 0;

        // Draw shaders write optional targets (normal, velocity, material) that a render target may not have; the
        // spec discards those writes, so the warning repeats for every such draw without pointing at a problem.
        if (!isError && callbackData->pMessageIdName != null
                     && new VkUtf8String(callbackData->pMessageIdName).ToString() == UnusedFragmentOutputMessageId)
            return VK_FALSE;

        var message = new VkUtf8String(callbackData->pMessage).ToString();

        if (isError && userData != (void*)InstanceCreationMarker)
            Interlocked.Increment(ref _validationErrorCount);

        // Called from native code: an exception escaping here (a log sink that has gone away, as a finished
        // test's output does) cannot unwind through the driver and aborts the process.
        try
        {
            if (isError)
                GraphicsLog.Error?.Invoke($"[Vulkan] {message}");
            else
                GraphicsLog.Warning?.Invoke($"[Vulkan] {message}");
        }
        catch (Exception)
        {
            // Nothing sensible left to report to.
        }

        return VK_FALSE;
    }

    private static int _validationErrorCount;
    private const nint InstanceCreationMarker = 1;
    private const string UnusedFragmentOutputMessageId = "Undefined-Value-ShaderOutputNotConsumed-DynamicRendering";

    /// <summary>
    /// The requested sample count, reduced to one the device offers for the ways this image will be used.
    /// An unsupported count is invalid usage, and RADV faults on it rather than refusing the image.
    /// </summary>
    private VkSampleCountFlags SupportedSampleCount(in TextureDescription description)
    {
        var requested = ToSampleCount(description.Samples.Count);

        if (requested == VkSampleCountFlags.Count1)
            return requested;

        var allowed = (VkSampleCountFlags)0x7f;

        if ((description.Usage & TextureUsage.RenderTarget) != 0)
            allowed &= _limits.framebufferColorSampleCounts;

        if ((description.Usage & TextureUsage.DepthStencil) != 0)
            allowed &= _limits.framebufferDepthSampleCounts;

        if ((description.Usage & TextureUsage.Sampled) != 0)
            allowed &= _limits.sampledImageColorSampleCounts;

        if ((description.Usage & TextureUsage.Storage) != 0)
            allowed &= _limits.storageImageSampleCounts;

        while (requested > VkSampleCountFlags.Count1 && (allowed & requested) == 0)
        {
            requested = (VkSampleCountFlags)((uint)requested >> 1);
        }

        if (requested < ToSampleCount(description.Samples.Count))
            GraphicsLog.WarnOnce($"{description.Samples.Count}x multisampling is not available here; using {(uint)requested}x.");

        return requested == 0 ? VkSampleCountFlags.Count1 : requested;
    }

    /// <summary>
    /// The sample count a pipeline draws with: the request, reduced to what a sampled render target and its depth
    /// buffer can both have - the same reduction <see cref="SupportedSampleCount"/> gives their images. Apple GPUs
    /// stop at 4, and Metal refuses a pipeline that asks for 8.
    /// </summary>
    internal VkSampleCountFlags SupportedRasterSampleCount(int count)
    {
        var requested = ToSampleCount(count);
        var allowed = _limits.framebufferColorSampleCounts & _limits.framebufferDepthSampleCounts & _limits.sampledImageColorSampleCounts;

        while (requested > VkSampleCountFlags.Count1 && (allowed & requested) == 0)
        {
            requested = (VkSampleCountFlags)((uint)requested >> 1);
        }

        return requested == 0 ? VkSampleCountFlags.Count1 : requested;
    }

    private static VkSampleCountFlags ToSampleCount(int count)
    {
        return count switch
                   {
                       >= 16 => VkSampleCountFlags.Count16,
                       >= 8  => VkSampleCountFlags.Count8,
                       >= 4  => VkSampleCountFlags.Count4,
                       >= 2  => VkSampleCountFlags.Count2,
                       _     => VkSampleCountFlags.Count1,
                   };
    }

    private VkPhysicalDevice PickPhysicalDevice(out uint queueFamilyIndex, out bool supportsMemoryBudget, out bool supportsSwapchain)
    {
        uint deviceCount = 0;
        InstanceApi.vkEnumeratePhysicalDevices(&deviceCount, null).CheckResult();

        if (deviceCount == 0)
            throw new InvalidOperationException("No GPU with Vulkan support found.");

        var devices = new VkPhysicalDevice[deviceCount];
        InstanceApi.vkEnumeratePhysicalDevices(devices).CheckResult();

        var best = VkPhysicalDevice.Null;
        queueFamilyIndex = 0;
        supportsMemoryBudget = false;
        supportsSwapchain = false;

        foreach (var candidate in devices)
        {
            if (!SupportsRequiredFeatures(candidate, out var hasMemoryBudget, out var hasSwapchain) || !TryFindGraphicsQueue(candidate, out var family))
                continue;

            InstanceApi.vkGetPhysicalDeviceProperties(candidate, out var properties);
            var isDiscrete = properties.deviceType == VkPhysicalDeviceType.DiscreteGpu;

            if (best.IsNull || isDiscrete)
            {
                best = candidate;
                queueFamilyIndex = family;
                supportsMemoryBudget = hasMemoryBudget;
                supportsSwapchain = hasSwapchain;

                if (isDiscrete)
                    break;
            }
        }

        if (best.IsNull)
        {
            throw new InvalidOperationException("No GPU supports Vulkan 1.3 with dynamic rendering, synchronization2, "
                                                + "scalar block layout, shader draw parameters and push descriptors.");
        }

        return best;
    }

    private bool SupportsRequiredFeatures(VkPhysicalDevice physicalDevice, out bool supportsMemoryBudget, out bool supportsSwapchain)
    {
        supportsMemoryBudget = false;
        supportsSwapchain = false;

        InstanceApi.vkGetPhysicalDeviceProperties(physicalDevice, out var properties);

        if (properties.apiVersion < VkVersion.Version_1_3)
            return false;

        VkPhysicalDeviceVulkan13Features features13 = new();
        VkPhysicalDeviceVulkan12Features features12 = new() { pNext = &features13 };
        VkPhysicalDeviceVulkan11Features features11 = new() { pNext = &features12 };
        VkPhysicalDeviceFeatures2 features2 = new() { pNext = &features11 };
        InstanceApi.vkGetPhysicalDeviceFeatures2(physicalDevice, &features2);

        if (!features13.dynamicRendering || !features13.synchronization2 || !features12.scalarBlockLayout || !features11.shaderDrawParameters)
            return false;

        uint extensionCount = 0;
        InstanceApi.vkEnumerateDeviceExtensionProperties(physicalDevice, null, &extensionCount, null).CheckResult();
        var extensions = new VkExtensionProperties[extensionCount];

        fixed (VkExtensionProperties* pointer = extensions)
        {
            InstanceApi.vkEnumerateDeviceExtensionProperties(physicalDevice, null, &extensionCount, pointer).CheckResult();
        }

        var hasPushDescriptor = false;

        for (var index = 0; index < extensions.Length; index++)
        {
            fixed (byte* namePointer = extensions[index].extensionName)
            {
                var name = new VkUtf8String(namePointer);
                hasPushDescriptor |= name == VK_KHR_PUSH_DESCRIPTOR_EXTENSION_NAME;
                supportsMemoryBudget |= name == VK_EXT_MEMORY_BUDGET_EXTENSION_NAME;
                supportsSwapchain |= name == VK_KHR_SWAPCHAIN_EXTENSION_NAME;
            }
        }

        return hasPushDescriptor;
    }

    private bool TryFindGraphicsQueue(VkPhysicalDevice physicalDevice, out uint familyIndex)
    {
        uint familyCount = 0;
        InstanceApi.vkGetPhysicalDeviceQueueFamilyProperties(physicalDevice, &familyCount, null);
        var families = new VkQueueFamilyProperties[familyCount];

        fixed (VkQueueFamilyProperties* pointer = families)
        {
            InstanceApi.vkGetPhysicalDeviceQueueFamilyProperties(physicalDevice, &familyCount, pointer);
        }

        for (familyIndex = 0; familyIndex < familyCount; familyIndex++)
        {
            var flags = families[familyIndex].queueFlags;

            if ((flags & VkQueueFlags.Graphics) != 0 && (flags & VkQueueFlags.Compute) != 0)
                return true;
        }

        return false;
    }

    private static bool IsInstanceExtensionAvailable(string extensionName)
    {
        uint count = 0;
        vkEnumerateInstanceExtensionProperties(&count, null).CheckResult();
        var extensions = new VkExtensionProperties[count];
        vkEnumerateInstanceExtensionProperties(extensions).CheckResult();

        for (var index = 0; index < extensions.Length; index++)
        {
            fixed (byte* namePointer = extensions[index].extensionName)
            {
                if (new VkUtf8String(namePointer).ToString() == extensionName)
                    return true;
            }
        }

        return false;
    }

    private bool HasDeviceExtension(VkPhysicalDevice physicalDevice, VkUtf8String extensionName)
    {
        uint count = 0;
        InstanceApi.vkEnumerateDeviceExtensionProperties(physicalDevice, null, &count, null).CheckResult();
        var extensions = new VkExtensionProperties[count];

        fixed (VkExtensionProperties* pointer = extensions)
        {
            InstanceApi.vkEnumerateDeviceExtensionProperties(physicalDevice, null, &count, pointer).CheckResult();
        }

        for (var index = 0; index < extensions.Length; index++)
        {
            fixed (byte* namePointer = extensions[index].extensionName)
            {
                if (new VkUtf8String(namePointer) == extensionName)
                    return true;
            }
        }

        return false;
    }

    /// <summary>The D3D11 behavior a portability driver (MoltenVK) cannot match, for when a render differs.</summary>
    private static void LogPortabilityGaps(in VkPhysicalDevicePortabilitySubsetFeaturesKHR features)
    {
        var missing = new List<string>();
        if (!features.constantAlphaColorBlendFactors) missing.Add("constantAlphaColorBlendFactors");
        if (!features.imageViewFormatReinterpretation) missing.Add("imageViewFormatReinterpretation");
        if (!features.imageViewFormatSwizzle) missing.Add("imageViewFormatSwizzle");
        if (!features.imageView2DOn3DImage) missing.Add("imageView2DOn3DImage");
        if (!features.multisampleArrayImage) missing.Add("multisampleArrayImage");
        if (!features.mutableComparisonSamplers) missing.Add("mutableComparisonSamplers");
        if (!features.pointPolygons) missing.Add("pointPolygons");
        if (!features.samplerMipLodBias) missing.Add("samplerMipLodBias");
        if (!features.separateStencilMaskRef) missing.Add("separateStencilMaskRef");
        if (!features.vertexAttributeAccessBeyondStride) missing.Add("vertexAttributeAccessBeyondStride");

        if (missing.Count > 0)
            GraphicsLog.WarnOnce("The Vulkan driver is a portability subset without: " + string.Join(", ", missing));
    }

    private static bool IsLayerAvailable(VkUtf8String layerName)
    {
        uint layerCount = 0;
        vkEnumerateInstanceLayerProperties(&layerCount, null).CheckResult();
        var layers = new VkLayerProperties[layerCount];
        vkEnumerateInstanceLayerProperties(layers).CheckResult();

        for (var index = 0; index < layers.Length; index++)
        {
            fixed (byte* namePointer = layers[index].layerName)
            {
                if (new VkUtf8String(namePointer) == layerName)
                    return true;
            }
        }

        return false;
    }

    public void Dispose()
    {
        Api.vkDeviceWaitIdle();
        ReleaseSurvivors();
        _nullResources?.Dispose();

        foreach (var pipeline in _pipelines.Values)
        {
            pipeline?.Dispose();
        }

        foreach (var pipeline in _computePipelines.Values)
        {
            pipeline?.Dispose();
        }

        for (var i = 0; i < FramesInFlight; i++)
        {
            RunRetired(ref _frames[i]);

            foreach (var pool in _frames[i].DescriptorPools)
            {
                Api.vkDestroyDescriptorPool(pool);
            }

            Api.vkDestroyFence(_frames[i].Fence);
            Api.vkDestroyCommandPool(_frames[i].Pool);
        }

        lock (_frames)
        {
            _deviceDestroyed = true;
        }

        Api.vkDestroyDevice();

        if (!_debugMessenger.IsNull)
            InstanceApi.vkDestroyDebugUtilsMessengerEXT(_debugMessenger);

        InstanceApi.vkDestroyInstance();
    }

    private struct FrameSlot
    {
        internal VkCommandPool Pool;
        internal VkCommandBuffer CommandBuffer;
        internal VkFence Fence;

        /** Counts every frame started on any slot; queries compare against it to know when their frame finished. */
        internal long Serial;

        internal List<Action<VkDeviceApi>> Retired;

        /// <summary>Only where push descriptors are not used; reset when the slot comes round again.</summary>
        internal List<VkDescriptorPool> DescriptorPools;
        internal int ActiveDescriptorPool;
    }

    /// <summary>
    /// A descriptor set that lives until this frame slot is reused. Pools are added as a frame needs them and
    /// kept, so a busy frame pays for the growth once.
    /// </summary>
    internal VkDescriptorSet AllocateDescriptorSet(VkDescriptorSetLayout layout)
    {
        ref var frame = ref _frames[_frameIndex];

        while (true)
        {
            if (frame.ActiveDescriptorPool == frame.DescriptorPools.Count)
                frame.DescriptorPools.Add(CreateDescriptorPool());

            var pool = frame.DescriptorPools[frame.ActiveDescriptorPool];
            VkDescriptorSetAllocateInfo allocateInfo = new()
                                                           {
                                                               descriptorPool = pool,
                                                               descriptorSetCount = 1,
                                                               pSetLayouts = &layout,
                                                           };

            VkDescriptorSet set;
            var result = Api.vkAllocateDescriptorSets(&allocateInfo, &set);
            if (result == VkResult.Success)
                return set;

            if (result is not (VkResult.ErrorOutOfPoolMemory or VkResult.ErrorFragmentedPool))
                result.CheckResult();

            frame.ActiveDescriptorPool++;
        }
    }

    private VkDescriptorPool CreateDescriptorPool()
    {
        const uint setsPerPool = 1024;
        var sizes = stackalloc VkDescriptorPoolSize[]
                        {
                            new() { type = VkDescriptorType.UniformBuffer, descriptorCount = setsPerPool * 4 },
                            new() { type = VkDescriptorType.StorageBuffer, descriptorCount = setsPerPool * 4 },
                            new() { type = VkDescriptorType.SampledImage, descriptorCount = setsPerPool * 4 },
                            new() { type = VkDescriptorType.Sampler, descriptorCount = setsPerPool * 2 },
                            new() { type = VkDescriptorType.StorageImage, descriptorCount = setsPerPool },
                        };

        VkDescriptorPoolCreateInfo poolInfo = new()
                                                  {
                                                      maxSets = setsPerPool,
                                                      poolSizeCount = 5,
                                                      pPoolSizes = sizes,
                                                  };

        Api.vkCreateDescriptorPool(&poolInfo, null, out var pool).CheckResult();
        return pool;
    }

    private static readonly VkUtf8String ValidationLayerName = "VK_LAYER_KHRONOS_validation"u8;
    private const string PortabilityEnumerationName = "VK_KHR_portability_enumeration";
    private const string SurfaceCapabilities2Name = "VK_KHR_get_surface_capabilities2";
    private static readonly VkUtf8String PresentTimingName = "VK_EXT_present_timing"u8;
    private static readonly VkUtf8String PresentId2Name = "VK_KHR_present_id2"u8;
    private static readonly VkUtf8String CalibratedTimestampsName = "VK_KHR_calibrated_timestamps"u8;

    private readonly VkInstance _instance;
    private readonly VkDevice _device;
    private readonly VkQueue _queue;
    private readonly uint _queueFamilyIndex;
    private readonly VkPhysicalDeviceLimits _limits;
    private readonly bool _supportsMipLodBias;
    private readonly bool _supportsGeometryShader;
    private readonly bool _supportsMemoryBudget;
    private readonly bool _supportsWin32ExternalMemory;
    private bool _supportsSwapchain;
    private readonly bool _debugNamesAvailable;
    private readonly VkDebugUtilsMessengerEXT _debugMessenger = VkDebugUtilsMessengerEXT.Null;
    private readonly object _queueLock = new();

    /** Unlike the recording slot, it stays on a submitted frame until the next one starts. Guarded by the lock on the frames. */
    private int _lastStartedFrameIndex;
    private readonly VulkanCommandList _commands;
    private readonly FrameSlot[] _frames = new FrameSlot[FramesInFlight];
    private readonly Dictionary<GraphicsPipelineDescription, VulkanPipeline?> _pipelines = [];
    private readonly Dictionary<ComputePipelineDescription, VulkanPipeline?> _computePipelines = [];
    /// <summary>Weak: an id handed to ImGui must not keep a view, and through it a texture, alive forever.</summary>
    private readonly Dictionary<ulong, WeakReference<VulkanTextureView>> _imGuiTextures = [];
    private readonly List<VulkanSwapchain> _pendingPresents = [];
    private readonly List<VulkanSwapchain> _acquiredSwapchains = [];
    private readonly ConditionalWeakTable<GpuResource, object> _liveResources = new();
    private static readonly object _trackedMarker = new();

    private VulkanNullResources? _nullResources;
    private long _allocatedBytes;
    private int _orphanCount;
    private volatile bool _deviceDestroyed;
    private ulong _nextImGuiTextureId;
    private int _frameIndex;
    private long _lastStartedFrameSerial;
    private long _completedFrameSerial;
    private bool _frameActive;
}
