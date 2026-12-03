#nullable enable
using System;
using System.Diagnostics;
using T3.Core.DataTypes;
using T3.Core.Operator.Interfaces;
using T3.Core.Operator.Slots;
using T3.Core.Resource;
using T3.Core.Resource.ShaderCompiling;
using T3.Core.Stats;
using T3.Core.Utils;
using ShaderCompiler = T3.Core.Resource.ShaderCompiling.ShaderCompiler;

namespace T3.Core.Operator;

/// <summary>
/// An interface for shader operators (PixelShader, VertexShader, etc.)
/// Shader updating can be complex, so this interface is used to provide the common functionality for all of them
/// </summary>
/// <typeparam name="T">The type of shader (i.e. T3.Core.DataTypes.PixelShader)</typeparam>

/// <summary>Lets a code operator choose its shader front end independently of the source marker.</summary>
public interface IShaderLanguageProvider
{
    InputSlot<int> Language { get; }
}

public interface IShaderCodeOperator<T> where T : AbstractShader
{
    public InputSlot<string> Code { get; }
    public Slot<T> ShaderSlot { get; }
    public InputSlot<string> EntryPoint { get; }
    public InputSlot<string> DebugName { get; }

    public void SetWarning(string message);

    void Initialize()
    {
        Action<EvaluationContext> invalidateShader = context => ShaderSlot.DirtyFlag.Invalidate();
        Code.UpdateAction += invalidateShader;
        EntryPoint.UpdateAction += invalidateShader;

        var languageSlot = (this as IShaderLanguageProvider)?.Language;
        if (languageSlot != null)
            languageSlot.UpdateAction += invalidateShader;

        ShaderSlot.UpdateAction += UpdateShader;
    }

    private void UpdateShader(EvaluationContext context)
    {
        // cache interface values to avoid additional virtual method calls
        var sourceSlot = Code;
        var entryPointSlot = EntryPoint;
        var debugNameSlot = DebugName;
        var languageSlot = (this as IShaderLanguageProvider)?.Language;

        var debugName = debugNameSlot.GetValue(context);
        var shaderSlot = ShaderSlot;
        var currentShader = shaderSlot.Value;
        if (currentShader != null)
            currentShader.Name = debugName ?? string.Empty;

        var languageChanged = languageSlot?.DirtyFlag.IsDirty ?? false;
        if (!sourceSlot.DirtyFlag.IsDirty && !entryPointSlot.DirtyFlag.IsDirty && !languageChanged)
        {
            return;
        }

        var previousSource = Code.Value;
        var newSource = sourceSlot.GetValue(context);
        if (previousSource == newSource && !languageChanged)
            return;
        
        var entryPoint = entryPointSlot.GetValue(context);
        var instance = sourceSlot.Parent;

        if (string.IsNullOrWhiteSpace(newSource))
        {
            SetWarning("Shader code is empty");
            return;
        }

        if (string.IsNullOrWhiteSpace(entryPoint))
        {
            SetWarning("Entry point is empty");
            return;
        }

        //Log.Debug($"Attempting to update shader \"{debugName}\" ({GetType().Name}) with entry point \"{entryPoint}\".");

        if (string.IsNullOrWhiteSpace(debugName))
        {
            debugName = $"{typeof(T).Name}";
        }

        var language = languageSlot == null ? ShaderLanguage.Hlsl : (ShaderLanguage)languageSlot.GetValue(context);
        var compilationArgs = new ShaderCompiler.ShaderCompilationArgs(
                                                                       SourceCode: newSource,
                                                                       EntryPoint: entryPoint,
                                                                       Owner: instance,
                                                                       Name: debugName,
                                                                       OldBytecode: currentShader?.CompiledBytecode,
                                                                       Language: language);
        
        // The cache key is the full source text, so a hit is always correct - no need to force recompilation.
        var startTime = Stopwatch.GetTimestamp();
        var compiled = ShaderCompiler.TryCompileShaderFromSource(compilationArgs, useCache: true, forceRecompile: false, out currentShader, out var errorMessage);
        var compileMilliseconds = Stopwatch.GetElapsedTime(startTime).TotalMilliseconds;
                
        shaderSlot.Value = currentShader!;
        shaderSlot.DirtyFlag.Clear();

        if (!compiled)
        {
            instance.LogErrorState(errorMessage);
            SetWarning(errorMessage);
            return;
        }

        instance.ClearErrorState();
        currentShader!.Name = debugName;

        // Only a slow compile is worth a note: the time of every successful one would show as a warning on the op and its code.
        SetWarning(compileMilliseconds >= SlowCompileThresholdMs ? $"{SlowCompilePrefix}{compileMilliseconds:0}ms" : string.Empty);
    }

    /// <summary>Starts the note set for a successful but slow compile, so the editor can show it as a note instead of a problem.</summary>
    public const string SlowCompilePrefix = "Compiling took ";

    private const double SlowCompileThresholdMs = 500;
}

public interface IShaderOperator<T> : IDescriptiveFilename where T : AbstractShader
{
    public InputSlot<string> Path { get; }
    InputSlot<string> IDescriptiveFilename.SourcePathSlot => Path;
    public Slot<T> ShaderSlot { get; }
    public InputSlot<string> EntryPoint { get; }
    public InputSlot<string> DebugName { get; }

    public void SetWarning(string message);
    
    protected string CachedEntryPoint { get; set; }
    void OnShaderUpdate(EvaluationContext context, T? shader);

    /// <summary>
    /// Outputs derived from the compiled shader (e.g. a compute shader's thread-group count) that must be
    /// re-invalidated when the shader file recompiles. A live recompile force-invalidates only the resource's
    /// dependent slots, so a second derived output must be listed here — otherwise downstream consumers keep
    /// the stale value until the graph is invalidated some other way (reconnect, restart).
    /// </summary>
    protected ISlot[]? ShaderDerivedOutputs => null;

    IResourceConsumer Instance => ShaderSlot.Parent;

    void Initialize()
    {
        var resource = ResourceManager.CreateShaderResource<T>(Path, () => CachedEntryPoint);
        var shaderSlot = ShaderSlot;
        resource.AddDependentSlots(shaderSlot);

        var derivedOutputs = ShaderDerivedOutputs;
        if (derivedOutputs != null)
            resource.AddDependentSlots(derivedOutputs);

        shaderSlot.UpdateAction = context =>
                                  {
                                      if (EntryPoint.DirtyFlag.IsDirty)
                                      {
                                          // we still need to recompile if the entrypoint changes
                                          resource.MarkFileAsChanged();
                                      }
                                      
                                      CachedEntryPoint = EntryPoint.GetValue(context) ?? string.Empty;
                                      
                                      // This is a hack to invalidate the input so that the op doesn't stay dirtly
                                      _ = DebugName.GetValue(context);
                                      
                                      var shader = resource.GetValue(context);
                                      ShaderSlot.Value = shader!;
                                      OnShaderUpdate(context, shader);
                                  };
    }
}