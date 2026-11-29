#nullable enable
using System.Diagnostics.CodeAnalysis;
using System.IO;
using T3.Core.Compilation;
using T3.Core.Operator;
using T3.Core.SystemUi;
using T3.Editor.Compilation;
using T3.Editor.Gui.Windows.SymbolLib;
using T3.Editor.UiModel.Commands;
using T3.Editor.UiModel.Commands.Graph;
using T3.Editor.UiModel.ProjectHandling;
using GraphUtils = T3.Editor.UiModel.Helpers.GraphUtils;

namespace T3.Editor.UiModel;

/// <summary>
/// And editor functionality that handles the c# compilation of symbol classes.
/// </summary>
internal partial class EditableSymbolProject
{
    protected override ReleaseInfo ReleaseInfo
    {
        get
        {
            if(AssemblyInformation.TryGetReleaseInfo(out var releaseInfo))
                return releaseInfo;

            throw new Exception($"No release info found for project {CsProjectFile.Name}");
        }
    }

    public bool TryCompile(string sourceCode, 
                           string newSymbolName, 
                           Guid newSymbolId, 
                           string nameSpace, 
                           [NotNullWhen(true)] out Symbol? newSymbol, 
                           [NotNullWhen(true)] out SymbolUi? newSymbolUi,
                           [NotNullWhen(false)] out string? failureLog)
    {
        var path = SymbolPathHandler.GetCorrectPath(newSymbolName, nameSpace, Folder, CsProjectFile.RootNamespace!, SourceCodeExtension);
            
        bool alreadyExists;

        _csFileWatcher.EnableRaisingEvents = false;
        MarkAsSaving();
        try
        {
            alreadyExists = File.Exists(path);
            File.WriteAllText(path, sourceCode);
            UnmarkAsSaving();
        }
        catch
        {
            failureLog = $"Could not write source code to {path}";
            newSymbol = null;
            newSymbolUi = null;
            UnmarkAsSaving();
            return false;
        }

        if (TryRecompile(true, out failureLog))
        {
            newSymbolUi = null;
            var gotSymbol = SymbolDict.TryGetValue(newSymbolId, out newSymbol) 
                            && SymbolUiDict.TryGetValue(newSymbolId, out newSymbolUi);
            if(gotSymbol)
            {
                newSymbolUi!.FlagAsModified();
                NotifySymbolStructureChange();
            }

            _allProjectsCache = null;
            return gotSymbol;
        }
        
        if (!alreadyExists)
        {
            // delete the newly created file
            try
            {
                File.Delete(path);
            }
            catch
            {
                Log.Error($"Could not delete source code at {path}");
            }
        }

        newSymbol = null;
        newSymbolUi = null;
        return false;
    }

    private bool TryRecompileWithNewSource(Symbol symbol, string newSource, [NotNullWhen(false)] out string? reason)
    {
        var id = symbol.Id;
        var gotCurrentSource = FilePathHandlers.TryGetValue(id, out var currentSourcePath);
        if (!gotCurrentSource || currentSourcePath!.SourceCodePath == null)
        {
            reason = $"Could not find original source code for symbol \"{symbol.Name}\"";
            return false;
        }

        string currentSourceCode;

        try
        {
            currentSourceCode = File.ReadAllText(currentSourcePath.SourceCodePath);
        }
        catch
        {
            reason = $"Could not read original source code at \"{currentSourcePath}\"";
            return false;
        }

        _pendingSource[id] = newSource;

        var symbolUi = SymbolUiDict[id];
        symbolUi.FlagAsModified();
            
        if (TryRecompile(true, out var failureLog))
        {
            reason = null;
            return true;
        }
            
        _pendingSource[id] = currentSourceCode;
        symbolUi.FlagAsModified();
        SaveModifiedSymbols();

        reason = failureLog;
        return false;
    }

    /// <summary>
    /// this currently is primarily used when re-ordering symbol inputs and outputs
    /// </summary>
    private static bool UpdateSymbolWithNewSource(Symbol symbol, string newSource, [NotNullWhen(false)] out string? reason)
    {
        if (symbol.SymbolPackage.IsReadOnly)
        {
            reason = $"Could not update symbol '{symbol.Name}' because it is not modifiable.";
            return false;
        }

        var editableSymbolPackage = (EditableSymbolProject)symbol.SymbolPackage;
        return editableSymbolPackage.TryRecompileWithNewSource(symbol, newSource, out reason);
    }

    /// <summary>
    /// Renames a namespace and its sub-namespaces, moving their operators to <paramref name="targetPackage"/>: one
    /// undo step that either completes or changes nothing.
    /// </summary>
    public static bool RenameNameSpaces(NamespaceTreeNode node, EditableSymbolProject sourcePackage, EditableSymbolProject targetPackage, string newNamespace, out string reason)
    {
        var sourceNamespace = node.GetAsString();
        List<MoveSymbolsCommand.Move> moves = [];
        foreach (var symbol in sourcePackage.SymbolDict.Values)
        {
            var isInNamespace = symbol.Namespace == sourceNamespace
                                || symbol.Namespace.StartsWith(sourceNamespace + ".", StringComparison.Ordinal);
            if (isInNamespace)
                moves.Add(new MoveSymbolsCommand.Move(symbol.Id, symbol.Namespace, newNamespace + symbol.Namespace[sourceNamespace.Length..]));
        }

        if (moves.Count == 0)
        {
            reason = string.Empty;
            return true;
        }

        return MoveSymbolsCommand.TryMoveAndRecord(sourcePackage, targetPackage, moves, out reason);
    }

    /** Moves the operator to another namespace, in its project or another one, as one undo step. */
    public static bool ChangeSymbolNamespace(Symbol symbol, string newNamespace, out string reason)
    {
        if (symbol.SymbolPackage is not EditableSymbolProject sourceProject)
        {
            reason = $"Source project {symbol.SymbolPackage} is not editable";
            return false;
        }

        if (!TryGetEditableProjectOfNamespace(newNamespace, out var targetProject))
        {
            reason = $"Could not find project for namespace {newNamespace}";
            return false;
        }

        if (symbol.Namespace == newNamespace)
        {
            reason = string.Empty;
            return true;
        }

        return MoveSymbolsCommand.TryMoveAndRecord(sourceProject, targetProject,
                                                   [new MoveSymbolsCommand.Move(symbol.Id, symbol.Namespace, newNamespace)], out reason);
    }

    // Internal so the debug protocol's reload request can recompile synchronously and
    // return the failure log; regular reloads go through the file-watcher path.
    internal bool TryRecompile(bool updatePackage, [NotNullWhen(false)] out string? failureLog)
    {
        lock (ProjectSetup.SymbolDataLock)
        {
            SaveModifiedSymbols();
            MarkAsSaving();
            AssemblyInformation.Unload();
            while (UnloadInProgress)
            {
                // wait for unload to finish
                System.Threading.Thread.Sleep(10);
            }

            bool success = false;
            if (CsProjectFile.TryRecompile(false, out failureLog))
            {
                AssemblyInformation.ChangeAssemblyDirectory(CsProjectFile.GetBuildTargetDirectory());
                success = true;
            }

            UnmarkAsSaving();
            _lastRecompilationTimeUtc = DateTime.UtcNow;

            if (updatePackage)
            {
                ProjectSetup.UpdateSymbolPackage(this);
            }

            return success;
        }
    }

    internal static bool TryGetEditableProjectOfNamespace(string targetNamespace, 
                                                          [NotNullWhen(true)]  out EditableSymbolProject? targetProject)
    {
        // The longest matching root namespace wins: "Examples.ByPixtur.x" belongs to Examples.ByPixtur, not to Examples
        targetProject = null;
        var matchedLength = -1;
        foreach (var project in AllProjects)
        {
            var projectNamespace = project.CsProjectFile.RootNamespace;
            if (string.IsNullOrEmpty(projectNamespace) || projectNamespace.Length <= matchedLength)
                continue;

            var isMatch = targetNamespace.StartsWith(projectNamespace, StringComparison.Ordinal)
                          && (targetNamespace.Length == projectNamespace.Length || targetNamespace[projectNamespace.Length] == '.');
            if (!isMatch)
                continue;

            targetProject = project;
            matchedLength = projectNamespace.Length;
        }

        return targetProject != null;
    }

    public bool TryGetPendingSourceCode(Guid symbolId, out string? sourceCode)
    {
        return _pendingSource.TryGetValue(symbolId, out sourceCode);
    }


    private readonly CodeFileWatcher _csFileWatcher;

    /// <param name="showFailureDialog">False for speculative edits the caller retries in a safer form if they fail.</param>
    public static bool RecompileSymbol(Symbol symbol, string newSource, bool flagDependentOpsAsModified, out string? reason, bool showFailureDialog = true)
    {
        if (!UpdateSymbolWithNewSource(symbol, newSource, out reason))
        {
            var title = $"Could not update symbol '{symbol.Name}'";
            if (showFailureDialog)
            {
                Log.Error(reason);
                BlockingWindow.Instance.ShowMessageBox(reason, title);
            }

            reason = title + ": " + reason;
            return false;
        }

        if (flagDependentOpsAsModified)
            FlagDependentOpsAsModified(symbol);
        return true;

        static void FlagDependentOpsAsModified(Symbol symbol)
        {
            List<SymbolUi> readOnlyDependents = [];
            int countModified = 0;
            foreach (var dependent in Structure.CollectDependingSymbols(symbol))
            {
                var package = (EditorSymbolPackage)dependent.SymbolPackage;
                if (!package.TryGetSymbolUi(dependent.Id, out var symbolUi))
                {
                    Log.Error($"Could not find symbol UI for [{dependent.Name}] ({dependent.Id})");
                    continue;
                }
                    
                if (!package.IsReadOnly)
                {
                    symbolUi.FlagAsModified();
                    countModified++;
                }
                else
                {
                    readOnlyDependents.Add(symbolUi);
                }
            }
            
            Log.Debug($"Modified {countModified} dependent symbols and {readOnlyDependents.Count} read-only dependent symbols.");

            if (readOnlyDependents.Count > 0)
            {
                var packages = readOnlyDependents.Select(x => x.Symbol.SymbolPackage).Distinct();
                foreach (var package in packages)
                {
                    Log.Warning($"Read-only symbol package {package.DisplayName} had a dependency modified. [{symbol.Id}]: {symbol.Name}");
                }

                foreach (var symbolUi in readOnlyDependents)
                {
                    symbolUi.UpdateConsistencyWithSymbol();
                }
            }
        }
    }
}