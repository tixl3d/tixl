using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Core.Resource;
using T3.Core.Resource.ShaderCompiling;
using Xunit;

namespace Core.Tests;

public class ShaderCompileFailuresTests
{
    [Fact]
    public void IdenticalSourceDoesNotShareDiagnosticsBetweenInputs()
    {
        var first = new ShaderOp();
        var second = new ShaderOp();
        var local = new ShaderCompileFailures.Diagnostic(true, "", 2, 1, "local error");
        var included = new ShaderCompileFailures.Diagnostic(true, "shared.hlsl", 5, 1, "include error");

        Record(first, local);
        Assert.Empty(ShaderCompileFailures.GetDiagnostics(second.Code));
        Record(second, included);
        Assert.Equal(local, Assert.Single(ShaderCompileFailures.GetDiagnostics(first.Code)));
        Assert.Equal(included, Assert.Single(ShaderCompileFailures.GetDiagnostics(second.Code)));

        Record(first, included);
        ShaderCompileFailures.Clear();
        Assert.Equal(included, Assert.Single(ShaderCompileFailures.GetDiagnostics(first.Code)));
        first.Code.Value = "edited source";
        Assert.Empty(ShaderCompileFailures.GetDiagnostics(first.Code));
        Assert.Equal(included, Assert.Single(ShaderCompileFailures.GetDiagnostics(second.Code)));
    }

    [Fact]
    public void ValidationFailureClearsPreviousCompilerDiagnostics()
    {
        var op = new ShaderOp();
        op.Code.UpdateAction = _ => op.Code.Value = "";
        ((IShaderCodeOperator<PixelShader>)op).Initialize();
        Record(op, new ShaderCompileFailures.Diagnostic(true, "", 1, 1, "old error"));

        op.ShaderSlot.GetValue(null!);

        Assert.Equal("Shader code is empty", op.Warning);
        op.Code.Value = "old source";
        Assert.Empty(ShaderCompileFailures.GetDiagnostics(op.Code));
    }

    private static void Record(ShaderOp op, ShaderCompileFailures.Diagnostic diagnostic)
    {
        var args = new ShaderCompiler.ShaderCompilationArgs(op.Code.Value, "main", op, "shader", null);
        ShaderCompileFailures.Record<PixelShader>(args, diagnostic.Text, [diagnostic]);
    }

    private sealed class ShaderOp : IShaderCodeOperator<PixelShader>, IResourceConsumer
    {
        public InputSlot<string> Code { get; } = new("old source");
        public Slot<PixelShader> ShaderSlot { get; } = new();
        public InputSlot<string> EntryPoint { get; } = new("main") { UpdateAction = null };
        public InputSlot<string> DebugName { get; } = new("shader") { UpdateAction = null };
        public string? Warning { get; private set; }
        public void SetWarning(string message) => Warning = message;
        public IReadOnlyList<IResourcePackage> AvailableResourcePackages => [];
        public T3.Core.Model.SymbolPackage? Package => null;
        public event Action<IResourceConsumer>? Disposing { add { } remove { } }
    }
}
