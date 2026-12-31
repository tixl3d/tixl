using System.Collections.Generic;
using SharpDX.D3DCompiler;
using T3.Core.Model;
using T3.Core.Resource;
using T3.Core.Resource.Assets;
using T3.Core.Resource.ShaderCompiling;
using Xunit;

namespace Core.Tests;

/// <summary>The inputs follow the D3D compiler's "file(line,columns): severity code: text" output.</summary>
public class FxcDiagnosticsTests
{
    [Fact]
    public void ClosingANestedIncludeDisposesOnlyTheRequestedStream()
    {
        var root = Directory.CreateTempSubdirectory();
        var package = new IncludePackage(root.FullName);
        try
        {
            var folder = root.CreateSubdirectory("shaders");
            var file = new FileInfo(Path.Combine(folder.FullName, $"{package.Id}.hlsl"));
            File.WriteAllText(file.FullName, "// shared include");
            AssetRegistry.RegisterPackageEntry(file, package, isDirectory: false);

            using var handler = new DX11ShaderCompiler.IncludeHandler();
            using var parent = handler.Open(IncludeType.Local, file.Name, null);
            using var child = handler.Open(IncludeType.Local, file.Name, parent);
            handler.Close(child);
            Assert.False(child.CanRead);
            Assert.True(parent.CanRead);

            Assert.Null(handler.Open(IncludeType.Local, "missing-" + file.Name, parent));
            handler.Close(parent);
            Assert.False(parent.CanRead);
        }
        finally
        {
            AssetRegistry.UnregisterPackage(package.Id);
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void TheMessageHasOnlyTheLineNumberNotTheColumns()
    {
        var parsed = new List<ShaderCompileFailures.Diagnostic>();

        var message = FxcDiagnostics.Describe("Blur.hlsl(40,5-12): error X3004: undeclared identifier 'q'", "Blur.hlsl", parsed);

        Assert.Equal("Line 40: undeclared identifier 'q'\n\nBlur.hlsl", message);
        Assert.Equal([new ShaderCompileFailures.Diagnostic(true, "", 40, 5, "undeclared identifier 'q'")], parsed);
    }

    [Fact]
    public void AnErrorInAnIncludeKeepsTheIncludeAndIsPreferredOverAnEarlierWarning()
    {
        const string output = """
                              Blur.hlsl(3,1): warning X3206: implicit truncation of vector type
                              C:\TiXL\Lib\shared\point.hlsl(12,3-33,4): error X3000: syntax error: unexpected token '}'
                              """;
        var parsed = new List<ShaderCompileFailures.Diagnostic>();

        var message = FxcDiagnostics.Describe(output, "Blur.hlsl", parsed);

        Assert.Equal("Line 12: syntax error: unexpected token '}'\n\nC:\\TiXL\\Lib\\shared\\point.hlsl", message);
        Assert.Equal([
                         new ShaderCompileFailures.Diagnostic(false, "", 3, 1, "implicit truncation of vector type"),
                         new ShaderCompileFailures.Diagnostic(true, @"C:\TiXL\Lib\shared\point.hlsl", 12, 3, "syntax error: unexpected token '}'"),
                     ], parsed);
    }

    [Fact]
    public void AnErrorWithoutLocationIsKeptWithLineZero()
    {
        var parsed = new List<ShaderCompileFailures.Diagnostic>();

        var message = FxcDiagnostics.Describe("error X3501: 'main': entrypoint not found", "Blur.hlsl", parsed);

        Assert.Equal("'main': entrypoint not found", message);
        Assert.Equal([new ShaderCompileFailures.Diagnostic(true, "", 0, 0, "'main': entrypoint not found")], parsed);
    }

    [Fact]
    public void OutputThatIsNotADiagnosticIsPassedThrough()
    {
        Assert.Equal("Access denied", FxcDiagnostics.Describe("Access denied", "Blur.hlsl", []));
    }

    private sealed class IncludePackage(string folder) : IResourcePackage
    {
        public string Name => "Lib";
        public string DisplayName => Name;
        public Guid Id { get; } = Guid.NewGuid();
        public string AssetsFolder => folder;
        public string Folder => folder;
        public string? RootNamespace => null;
        public ResourceFileWatcher? FileWatcher => null;
        public bool IsReadOnly => true;
        public IReadOnlyCollection<DependencyCounter> Dependencies => [];
    }
}
