#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using T3.Core.DataTypes;
using T3.Core.IO;
using T3.Core.Logging;
using T3.Core.Model;
using T3.Core.Resource.Assets;
using T3.Core.Utils;

namespace T3.Core.Resource.ShaderCompiling;

public abstract partial class ShaderCompiler
{
    /// <summary>
    /// Compiles shader source with whichever compiler the platform uses. HLSL is the default; a `.glsl`
    /// source or template name selects Slang's GLSL front end. An operator passes itself as the owner so its
    /// includes resolve against its package; shaders with no includes and no operator behind them - the
    /// editor's own ImGui shaders - pass none.
    /// </summary>
    public static bool TryCompileShaderFromSource<TShader>(ShaderCompilationArgs args, bool useCache,
                                                             bool forceRecompile, [NotNullWhen(true)] out TShader? shader, out string reason)
        where TShader : AbstractShader
    {
        var includes = GetIncludesFrom(args.SourceCode);
        var consumer = args.Owner;

        foreach (var include in includes)
        {
            var includeAddress = "Lib:shaders/" + include;
            if (!AssetRegistry.TryResolveAddress(includeAddress, consumer, out _, out _))
            {
                reason = $"Can't find include file: {includeAddress}";
                shader = null;
                return false;
            }
        }
        
        if (string.IsNullOrWhiteSpace(args.EntryPoint))
            args.EntryPoint = "main";

        var hash = Instance.ComputeStableHash(args, typeof(TShader).Name);
        hash = AddIncludedSourcesToHash(args.SourceCode, consumer, hash, []);
        bool success = false;
        bool loadedFromCache = false;
        byte[]? compiledBlob;
        var diagnostics = new List<ShaderCompileFailures.Diagnostic>();

        if (useCache)
        {
            lock (_shaderCacheLock)
            {
                if (!forceRecompile && TryLoadCached(hash, out compiledBlob, out reason))
                {
                    success = true;
                    loadedFromCache = true;
                    Interlocked.Increment(ref _cachedShaderCount);
                    RecordCacheOwner(hash, args.Owner);
                }
                else
                {
                    // Logged before compiling so a hanging or slow shader is identifiable from the log tail
                    Log.Debug($"Compiling {args.Name} @{args.EntryPoint}...");
                    Stopwatch timer = Stopwatch.StartNew();
                    if (Instance.CompileShaderFromSource<TShader>(args, out compiledBlob, out reason, diagnostics))
                    {
                        timer.Stop();
                        success = true;
                        Interlocked.Increment(ref _compiledShaderCount);
                        CacheSuccessfulCompilation(args.OldBytecode, hash, compiledBlob);
                        RecordCacheOwner(hash, args.Owner);
                        reason = $"{timer.Elapsed.TotalMilliseconds:0.0}ms";
                    }
                }
            }
        }
        else
        {   
            Stopwatch timer = Stopwatch.StartNew();
            if (Instance.CompileShaderFromSource<TShader>(args, out compiledBlob, out reason, diagnostics))
            {   
                timer.Stop();
                reason = $"{timer.Elapsed.TotalMilliseconds:0.0}ms";
                success = true;
            }
        }

        var name = args.Name;
        if (success)
        {
            Instance.CreateShaderInstance(name, compiledBlob, out TShader s);
            shader = s; // make nullable happy
            if (!loadedFromCache || CoreSettings.Config.LogFileEvents)
                Log.Debug($"Compiled {name} @{args.EntryPoint} ({reason})");
            return true;
        }

        // Kept for inspection: a generated shader has no file to open afterwards, and the assembled source is
        // the only place the offending line can be seen.
        ShaderCompileFailures.Record(args, reason, diagnostics);
        reason = $"Failed to compile {name}: {reason}";
        shader = null;
        return false;

        static bool TryLoadCached(ulong hash, [NotNullWhen(true)] out byte[]? compiledBlob, out string reason)
        {
            if (_shaderBytecodeCache.TryGetValue(hash, out compiledBlob))
            {
                reason = string.Empty;
                
                if(CoreSettings.Config.LogFileEvents)
                    reason = "Shader already compiled.";
                
                return true;
            }

            if (TryLoadBytecodeFromDisk(hash, out compiledBlob))
            {
                reason = string.Empty;
                CacheShaderInMemory(compiledBlob, hash, compiledBlob);
                
                if(CoreSettings.Config.LogFileEvents)
                    reason = $"Loaded cached shader from disk ({hash}).";
                
                return true;
            }

            reason = "No cached shader found.";
            return false;
        }
    }

    /// <summary>
    /// A simple method to prepare <see cref="ShaderCompilationArgs"/> before calling the actual shader compilation.
    /// </summary>
    private static bool TryPrepareSourceFile(ShaderCompilationFileArgs fileArgs,
                                             out string errorMessage, out ShaderCompilationArgs args)
    {
        var fileResource = fileArgs.FileResource;
        var file = fileResource.FileInfo;
        if (file is null || !file.Exists)
        {
            errorMessage = $"Shader file '{fileResource.AbsolutePath}' not found.";
            Log.Error(errorMessage);
            args = default;
            return false;
        }

        try
        {
            var sourceCodeText = File.ReadAllText(fileResource.AbsolutePath);
            errorMessage = string.Empty;
            var directoryPackage = new ShaderResourcePackage(file.Directory!);
            IResourceConsumer consumer;
            if (fileArgs.Owner != null)
            {
                var packages = fileArgs.Owner.AvailableResourcePackages.Append(directoryPackage).ToArray();
                consumer = new TempResourceConsumer(packages);
            }
            else
            {
                consumer = new TempResourceConsumer([directoryPackage]);
            }
            
            args = new ShaderCompilationArgs(sourceCodeText, fileArgs.EntryPoint, consumer, file.Name, fileArgs.OldBytecode);
            return true;
        }
        catch (Exception e)
        {
            errorMessage = $"Failed to read shader file '{fileResource.AbsolutePath}'.\n{e.Message}";
            Log.Error(errorMessage);
            args = default;
            return false;
        }
    }

    public static IEnumerable<string> GetIncludesFrom(string shaderText)
    {
        // todo - optimize with spans
        return shaderText.Split('\n')
                                 .Where(l => l.StartsWith("#include"))
                                 .Select(x => x.Split('\"'))
                                 .Where(x => x.Length > 1)
                                 .Select(x => x[1]);
    }

    /// <summary>Detects GLSL from the source or template file name.</summary>
    internal static bool IsGlslName(string? name) =>
        name?.EndsWith(".glsl", StringComparison.OrdinalIgnoreCase) == true;

    internal record struct ShaderCompilationFileArgs(
        FileResource FileResource, 
        string EntryPoint, 
        IResourceConsumer? Owner, 
        byte[]? OldBytecode);
    
    /// <summary>Shaders compiled from source since startup (excludes cache hits).</summary>
    public static int CompiledShaderCount => _compiledShaderCount;

    /// <summary>Shaders served from the in-memory or on-disk cache since startup.</summary>
    public static int CachedShaderCount => _cachedShaderCount;

    private static int _compiledShaderCount;
    private static int _cachedShaderCount;

    public record struct ShaderCompilationArgs(
        string SourceCode, 
        string EntryPoint, 
        IResourceConsumer? Owner, 
        string Name, 
        byte[]? OldBytecode)
    {
        internal bool IsGenerated { get; init; }
        internal readonly bool IsGlsl => IsGlslName(Name);

        // Only .glsl opts generated code out of HLSL. Preserve other file languages such as .slang.
        internal readonly string SourceExtension
        {
            get
            {
                if (IsGenerated)
                    return IsGlsl ? ".glsl" : ".hlsl";

                var extension = Path.GetExtension(Name);
                return string.IsNullOrEmpty(extension) ? ".hlsl" : extension.ToLowerInvariant();
            }
        }
    }

    
    public sealed class ShaderResourcePackage : IResourcePackage
    {
        public string DisplayName => AssetsFolder;
        public Guid Id => AssetsFolder.GenerateGuidFromString(); 
        public string Name => string.Empty;
        public string AssetsFolder { get; }
        public string Folder => ".";
        public ResourceFileWatcher? FileWatcher => _resourceConsumer?.Package?.FileWatcher;
        public string? RootNamespace => _resourceConsumer?.Package?.RootNamespace;
        public bool IsReadOnly => true;
        public IReadOnlyCollection<DependencyCounter> Dependencies => _resourceConsumer?.Package?.Dependencies ?? Array.Empty<DependencyCounter>();
        private readonly IResourceConsumer? _resourceConsumer = null;

        public ShaderResourcePackage(FileInfo shaderFile)
        {
            AssetsFolder = shaderFile.DirectoryName!;
            new List<IResourcePackage> { this };
        }

        internal ShaderResourcePackage(DirectoryInfo directoryInfo)
        {
            AssetsFolder = directoryInfo.FullName;
            new List<IResourcePackage> { this };
        }

        // public ShaderResourcePackage(IResourceConsumer resourceConsumer)
        // {
        //     _resourceConsumer = resourceConsumer;
        //     ResourcesFolder = resourceConsumer.Package!.ResourcesFolder;
        //     AvailableResourcePackages = resourceConsumer.AvailableResourcePackages;
        // }
        //
        // public ShaderResourcePackage(FileInfo shaderFile, IResourceConsumer resourceConsumer)
        // {
        //     _resourceConsumer = resourceConsumer;
        //     ResourcesFolder = shaderFile?.DirectoryName ?? resourceConsumer?.Package!.ResourcesFolder!;
        //     
        //     if(ResourcesFolder == null)
        //         throw new ArgumentException("ResourcesFolder must not be null");
        //
        //     if (resourceConsumer != null)
        //     {
        //         var ownerPackages = resourceConsumer.AvailableResourcePackages;
        //         var availableResourcePackages = new List<IResourcePackage>(ownerPackages.Count + 1)
        //                                             {
        //                                                 this
        //                                             };
        //
        //         availableResourcePackages.AddRange(ownerPackages);
        //         AvailableResourcePackages = availableResourcePackages;
        //     }
        //     else
        //     {
        //         AvailableResourcePackages = new List<IResourcePackage> { this };
        //     }
        // }

        //public SymbolPackage? Package => _resourceConsumer?.Package;
        //public event Action? Disposing;
    }
}