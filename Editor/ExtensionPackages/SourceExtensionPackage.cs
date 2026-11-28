#nullable enable
using T3.Core.Compilation;
using T3.Editor.UiModel;

namespace T3.Editor.ExtensionPackages;

/// <summary>
/// A read-only package in project layout: operators with their .t3 and .t3ui files in Symbols/, assets in Assets/,
/// and the assembly in a separate build folder. Lets an extension installed as source load without copying its
/// content into a build.
/// </summary>
internal sealed class SourceExtensionPackage(AssemblyInformation assembly, string folder) : EditorSymbolPackage(assembly, folder)
{
    protected override IEnumerable<string> SymbolSearchFiles => FindFilesOfType(SymbolExtension);
    protected override IEnumerable<string> SymbolUiSearchFiles => FindFilesOfType(SymbolUiExtension);
    protected override IEnumerable<string> SourceCodeSearchFiles => FindFilesOfType(SourceCodeExtension);
}
