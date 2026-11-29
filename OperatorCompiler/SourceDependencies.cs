using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace T3.OperatorCompiler;

/// <summary>
/// Which source files of a project use types declared in other source files of the same project, resolved with the
/// compiler's semantic model on the compilation the project builds with. Lets the editor move code between projects
/// without leaving behind a type the moved code needs.
/// </summary>
public static class SourceDependencies
{
    /// <summary>
    /// Maps the full path of every source file of the project to the full paths of the other source files of the
    /// project that declare a type it uses. Generated sources are left out. Works on projects the in-process compiler
    /// can't build as well; unresolved references only hide dependencies on those references.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlySet<string>> Find(string projectPath, string configuration, CompilerSupport support)
    {
        var project = new EvaluatedProject(projectPath, configuration);
        var compilation = InProcessCompiler.CreateCompilation(project, support, out _, out _);

        var projectFiles = new HashSet<string>(PathComparer);
        foreach (var file in project.EnumerateCompileFiles())
            projectFiles.Add(Path.GetFullPath(file));

        var result = new Dictionary<string, IReadOnlySet<string>>(PathComparer);
        foreach (var tree in compilation.SyntaxTrees)
        {
            if (string.IsNullOrEmpty(tree.FilePath))
                continue;

            var path = Path.GetFullPath(tree.FilePath);
            if (!projectFiles.Contains(path))
                continue;

            var model = compilation.GetSemanticModel(tree);
            var usedFiles = new HashSet<string>(PathComparer);
            foreach (var name in tree.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>())
            {
                var info = model.GetSymbolInfo(name);
                AddDeclaringFiles(info.Symbol, projectFiles, usedFiles);
                foreach (var candidate in info.CandidateSymbols)
                    AddDeclaringFiles(candidate, projectFiles, usedFiles);
            }

            usedFiles.Remove(path);
            result[path] = usedFiles;
        }

        return result;
    }

    /** A member counts through the type that declares it, a nested type through its outer types. */
    private static void AddDeclaringFiles(ISymbol? symbol, HashSet<string> projectFiles, HashSet<string> usedFiles)
    {
        var type = symbol as INamedTypeSymbol ?? symbol?.ContainingType;
        while (type != null)
        {
            foreach (var reference in type.OriginalDefinition.DeclaringSyntaxReferences)
            {
                if (string.IsNullOrEmpty(reference.SyntaxTree.FilePath))
                    continue;

                var file = Path.GetFullPath(reference.SyntaxTree.FilePath);
                if (projectFiles.Contains(file))
                    usedFiles.Add(file);
            }

            type = type.ContainingType;
        }
    }

    private static readonly StringComparer PathComparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
}
