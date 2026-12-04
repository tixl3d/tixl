#nullable enable
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using T3.Core.Model;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Core.Resource.Assets;
using T3.Editor.Compilation;
using T3.OperatorCompiler;
using GraphUtils = T3.Editor.UiModel.Helpers.GraphUtils;

namespace T3.Editor.UiModel;

/// <summary>
/// Moving operators to other namespaces and projects as one step that either completes or changes nothing.
/// </summary>
internal sealed partial class EditableSymbolProject
{
    /** An operator of this project and the namespace it moves to. */
    internal readonly record struct SymbolMove(Guid SymbolId, string NewNamespace);

    /// <summary>
    /// Moves operators of this project to new namespaces in <paramref name="target"/> (which may be this project).
    /// Helper code that only the moved operators use, e.g. in Utils/, moves along. Refuses a move that would leave
    /// code behind the moved operators need, or take code that staying code needs. Both projects are compiled; if
    /// either fails, everything is put back and <paramref name="reason"/> holds the first errors. After a successful
    /// move to another project, the assets only the moved operators use move along as well.
    /// </summary>
    internal bool TryMoveSymbols(IReadOnlyList<SymbolMove> moves, EditableSymbolProject target, out string reason)
    {
        SaveModifiedSymbols();
        if (target != this)
            target.SaveModifiedSymbols();

        if (!TryPrepareOperatorMoves(moves, out var operators, out reason))
            return false;

        var namespaceChanges = new List<(string OldNamespace, string NewNamespace)>();
        foreach (var moved in operators)
        {
            if (moved.OldCodeNamespace != moved.NewCodeNamespace && !namespaceChanges.Contains((moved.OldCodeNamespace, moved.NewCodeNamespace)))
                namespaceChanges.Add((moved.OldCodeNamespace, moved.NewCodeNamespace));
        }

        // Longest first, so a sub-namespace isn't caught by the rule of its parent
        namespaceChanges.Sort((a, b) => b.OldNamespace.Length.CompareTo(a.OldNamespace.Length));

        var helpers = new List<MovedFile>();
        if (target != this && !TryPrepareHelperMoves(operators, target, namespaceChanges, helpers, out reason))
            return false;

        string failureLog;
        try
        {
            ApplyMove(operators, helpers, target, namespaceChanges);
            if (TryCompileAfterMove(target, out failureLog))
            {
                ProjectSetup.UpdateSymbolPackages(target == this ? [this] : [this, target]);
                if (target != this)
                    TryMoveAssetsUsedOnlyBy(operators, target);

                reason = string.Empty;
                return true;
            }

            failureLog = "The operators were not moved, because the code would not compile afterwards:\n" + FirstLines(failureLog, MaxReportedLines);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // A locked or vanished file part way through: put back what was moved so far
            failureLog = $"The operators were not moved, because a file could not be written: {e.Message}";
        }

        TryRevertMove(operators, helpers, target);
        reason = failureLog;
        return false;
    }

    /** The move itself succeeded at this point, so a failing asset only stays where it is. */
    private void TryMoveAssetsUsedOnlyBy(List<MovedOperator> operators, EditableSymbolProject target)
    {
        try
        {
            MoveAssetsUsedOnlyBy(operators, target);
        }
        catch (Exception e)
        {
            Log.Warning($"The operators were moved to {target.DisplayName}, but moving their assets failed: {e.Message}");
        }
    }

    private void TryRevertMove(List<MovedOperator> operators, List<MovedFile> helpers, EditableSymbolProject target)
    {
        try
        {
            RevertMove(operators, helpers, target);
        }
        catch (Exception e)
        {
            Log.Error($"Could not undo the move of {operators.Count} operator(s) from {DisplayName}; check both projects: {e.Message}");
        }
    }

    private bool TryPrepareOperatorMoves(IReadOnlyList<SymbolMove> moves, out List<MovedOperator> operators, out string reason)
    {
        operators = new List<MovedOperator>(moves.Count);
        foreach (var move in moves)
        {
            if (!SymbolDict.TryGetValue(move.SymbolId, out var symbol))
            {
                reason = $"{DisplayName} has no operator {move.SymbolId}.";
                return false;
            }

            if (HasHome && ReleaseInfo.HomeGuid == symbol.Id)
            {
                reason = $"[{symbol.Name}] is the home operator of {DisplayName} and can't be moved.";
                return false;
            }

            if (!FilePathHandlers.TryGetValue(symbol.Id, out var pathHandler) || pathHandler.SourceCodePath == null)
            {
                reason = $"Could not find the source code of [{symbol.Name}].";
                return false;
            }

            if (!GraphUtils.TryConvertToValidCodeNamespace(symbol.Namespace, out var oldCodeNamespace)
                || !GraphUtils.TryConvertToValidCodeNamespace(move.NewNamespace, out var newCodeNamespace))
            {
                reason = $"{move.NewNamespace} is not a valid namespace.";
                return false;
            }

            var sourcePath = Path.GetFullPath(pathHandler.SourceCodePath);
            string code;
            try
            {
                code = File.ReadAllText(sourcePath);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                reason = $"Could not read the source code of [{symbol.Name}]: {e.Message}";
                return false;
            }
            if (_namespaceWithAtSign.IsMatch(code))
            {
                reason = $"Can't move [{symbol.Name}]: its namespace contains '@'.";
                return false;
            }

            operators.Add(new MovedOperator(symbol.Id, symbol.Name, sourcePath, code, oldCodeNamespace, newCodeNamespace));
        }

        reason = string.Empty;
        return true;
    }

    /// <summary>
    /// Finds the code outside the moved operators that has to move with them, and refuses if staying code and moved
    /// code depend on each other.
    /// </summary>
    private bool TryPrepareHelperMoves(List<MovedOperator> operators, EditableSymbolProject target,
                                       List<(string OldNamespace, string NewNamespace)> namespaceChanges, List<MovedFile> helpers,
                                       out string reason)
    {
        IReadOnlyDictionary<string, IReadOnlySet<string>> dependencies;
        try
        {
            dependencies = SourceDependencies.Find(CsProjectFile.FullPath, CsProjectFile.EditorBuildMode.ToString(), Compiler.InProcessCompilerSupport);
        }
        catch (Exception e)
        {
            reason = $"Could not check what the moved operators depend on: {e.Message}";
            return false;
        }

        var comparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
        var operatorNamesByFile = new Dictionary<string, string>(comparer);
        foreach (var (id, pathHandler) in FilePathHandlers)
        {
            if (pathHandler.SourceCodePath != null && SymbolDict.TryGetValue(id, out var symbol))
                operatorNamesByFile[Path.GetFullPath(pathHandler.SourceCodePath)] = $"[{symbol.Name}]";
        }

        string Describe(string file) => operatorNamesByFile.TryGetValue(file, out var name) ? name : Path.GetRelativePath(Folder, file);

        var moving = new HashSet<string>(comparer);
        foreach (var moved in operators)
            moving.Add(moved.SourcePath);

        var helperFiles = new List<string>();
        var problems = new List<string>();
        var toVisit = new Queue<string>(moving);
        while (toVisit.TryDequeue(out var file))
        {
            if (!dependencies.TryGetValue(file, out var usedFiles))
                continue;

            foreach (var usedFile in usedFiles)
            {
                if (moving.Contains(usedFile))
                    continue;

                if (operatorNamesByFile.ContainsKey(usedFile))
                {
                    problems.Add($"{Describe(file)} uses the code of {Describe(usedFile)}, which stays in {DisplayName}.");
                    continue;
                }

                moving.Add(usedFile);
                helperFiles.Add(usedFile);
                toVisit.Enqueue(usedFile);
            }
        }

        foreach (var (file, usedFiles) in dependencies)
        {
            if (moving.Contains(file))
                continue;

            foreach (var usedFile in usedFiles)
            {
                if (moving.Contains(usedFile))
                    problems.Add($"{Describe(file)} stays in {DisplayName} but uses {Describe(usedFile)}.");
            }
        }

        if (problems.Count > 0)
        {
            reason = "These operators can't be moved on their own:\n" + string.Join('\n', problems.Distinct().Take(MaxReportedLines));
            return false;
        }

        foreach (var file in helperFiles)
        {
            var relativePath = Path.GetRelativePath(Folder, file);
            var targetPath = Path.GetFullPath(Path.Combine(target.Folder, relativePath));
            if (File.Exists(targetPath))
            {
                reason = $"{target.DisplayName} already has a file {relativePath}, which would be replaced by the helper code of the moved operators.";
                return false;
            }

            bool hasByteOrderMark;
            string code;
            try
            {
                hasByteOrderMark = File.ReadAllBytes(file).AsSpan().StartsWith(_utf8WithBom.Preamble);
                code = File.ReadAllText(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                reason = $"Could not read {relativePath}: {e.Message}";
                return false;
            }

            helpers.Add(new MovedFile(file, targetPath, code, RewriteNamespaces(code, namespaceChanges), hasByteOrderMark));
        }

        reason = string.Empty;
        return true;
    }

    private void ApplyMove(List<MovedOperator> operators, List<MovedFile> helpers, EditableSymbolProject target,
                           List<(string OldNamespace, string NewNamespace)> namespaceChanges)
    {
        foreach (var moved in operators)
        {
            target._pendingSource[moved.SymbolId] = RewriteNamespaces(moved.OriginalCode, namespaceChanges);
            SymbolUiDict[moved.SymbolId].FlagAsModified();
            if (target != this)
                GiveSymbolToPackage(moved.SymbolId, target);
        }

        MoveFiles(helpers, target, toTarget: true);
        NotifySymbolStructureChange();
    }

    private bool TryCompileAfterMove(EditableSymbolProject target, out string failureLog)
    {
        if (target == this)
            return TryRecompile(false, out failureLog!);

        // Keeps the target's file watcher quiet while the source project saves the moved files into it
        target.MarkAsSaving();
        var sourceCompiled = TryRecompile(false, out var sourceLog);
        target.UnmarkAsSaving();
        if (!sourceCompiled)
        {
            failureLog = sourceLog ?? "";
            return false;
        }

        var targetCompiled = target.TryRecompile(false, out var targetLog);
        failureLog = targetLog ?? "";
        return targetCompiled;
    }

    /** Puts operators, sources and helper files back and compiles both projects again, so the loaded code matches the files. */
    private void RevertMove(List<MovedOperator> operators, List<MovedFile> helpers, EditableSymbolProject target)
    {
        foreach (var moved in operators)
        {
            if (target != this && target.SymbolDict.ContainsKey(moved.SymbolId))
                target.GiveSymbolToPackage(moved.SymbolId, this);

            target._pendingSource.Remove(moved.SymbolId);
            _pendingSource[moved.SymbolId] = moved.OriginalCode;
            SymbolUiDict[moved.SymbolId].FlagAsModified();
        }

        MoveFiles(helpers, target, toTarget: false);
        if (target != this)
            target.SaveModifiedSymbols();

        if (!TryRecompile(false, out var sourceLog))
            Log.Error($"{DisplayName} doesn't compile after undoing the move:\n{FirstLines(sourceLog, MaxReportedLines)}");
        if (target != this && !target.TryRecompile(false, out var targetLog))
            Log.Error($"{target.DisplayName} doesn't compile after undoing the move:\n{FirstLines(targetLog, MaxReportedLines)}");

        ProjectSetup.UpdateSymbolPackages(target == this ? [this] : [this, target]);
        NotifySymbolStructureChange();
    }

    /// <summary>
    /// Moves the assets of this project that only the moved operators use (their defaults and their children's
    /// inputs) to the same path below the target's Assets folder, rewriting every address. An asset that staying
    /// operators use too, directly or through a folder, stays here and is reported, since the moved operators now
    /// depend on this project for it.
    /// </summary>
    private void MoveAssetsUsedOnlyBy(List<MovedOperator> operators, EditableSymbolProject target)
    {
        var movedIds = new HashSet<Guid>();
        foreach (var moved in operators)
            movedIds.Add(moved.SymbolId);

        var usedByMoved = new Dictionary<string, Asset>(StringComparer.OrdinalIgnoreCase);
        var usedByOthers = new List<string>();
        foreach (var package in SymbolPackage.AllPackages)
        {
            foreach (var symbol in package.Symbols.Values)
            {
                var isMoved = movedIds.Contains(symbol.Id);
                foreach (var value in StringValuesOf(symbol))
                {
                    if (!TryGetOwnAsset(value, out var asset))
                        continue;

                    if (isMoved)
                        usedByMoved[asset.Address] = asset;
                    else
                        usedByOthers.Add(asset.Address);
                }
            }
        }

        var toMove = new List<Asset>();
        foreach (var asset in usedByMoved.Values)
        {
            if (IsUsedThrough(asset.Address, usedByOthers))
            {
                Log.Warning($"{asset.Address} stays in {DisplayName}: operators that stay there use it too. The moved operators keep using it from there.");
                continue;
            }

            // A file inside a folder that moves goes with the folder
            if (!usedByMoved.Keys.Any(other => other != asset.Address && other.EndsWith('/') && asset.Address.StartsWith(other, StringComparison.OrdinalIgnoreCase)))
                toMove.Add(asset);
        }

        var movedCount = 0;
        foreach (var asset in toMove)
        {
            if (TryMoveAssetTo(asset, target))
                movedCount++;
        }

        if (movedCount == 0)
            return;

        SaveModifiedSymbols();
        target.SaveModifiedSymbols();
        Log.Info($"Moved {movedCount} asset(s) used only by the moved operators from {DisplayName} to {target.DisplayName}.");
    }

    private bool TryMoveAssetTo(Asset asset, EditableSymbolProject target)
    {
        var sourcePath = asset.FullPath.TrimEnd('/');
        var relativePath = Path.GetRelativePath(AssetsFolder, sourcePath);
        var targetPath = Path.GetFullPath(Path.Combine(target.AssetsFolder, relativePath));
        try
        {
            if (asset.IsDirectory)
            {
                if (Directory.Exists(targetPath))
                {
                    Log.Warning($"{asset.Address} stays in {DisplayName}: {target.DisplayName} already has a folder {relativePath}.");
                    return false;
                }

                CreateAssetFolders(Path.GetDirectoryName(targetPath)!, target);
                Directory.Move(sourcePath, targetPath);
            }
            else if (File.Exists(targetPath))
            {
                if (!FilesAreEqual(sourcePath, targetPath))
                {
                    Log.Warning($"{asset.Address} stays in {DisplayName}: {target.DisplayName} already has a different file {relativePath}.");
                    return false;
                }

                // The target already has the same file; use it and drop this copy
                File.Delete(sourcePath);
            }
            else
            {
                CreateAssetFolders(Path.GetDirectoryName(targetPath)!, target);
                File.Move(sourcePath, targetPath);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Warning($"Could not move {asset.Address} to {target.DisplayName}: {e.Message}");
            return false;
        }

        AssetRegistry.UpdateMovedAsset(sourcePath, targetPath);
        DeleteFolderIfEmpty(Path.GetDirectoryName(sourcePath)!, AssetsFolder);
        return true;
    }

    /** Creates the folder and its missing parents below the target's Assets folder and registers each new one. */
    private static void CreateAssetFolders(string folder, EditableSymbolProject target)
    {
        var root = Path.GetFullPath(target.AssetsFolder);
        var missing = new Stack<string>();
        for (var current = Path.GetFullPath(folder); current.Length > root.Length && !Directory.Exists(current); current = Path.GetDirectoryName(current)!)
            missing.Push(current);

        while (missing.TryPop(out var created))
        {
            Directory.CreateDirectory(created);
            AssetRegistry.RegisterPackageEntry(new DirectoryInfo(created), target, isDirectory: true);
        }
    }

    /** An asset of this project, not a linked folder, that the value addresses (folder addresses may omit the trailing slash). */
    private bool TryGetOwnAsset(string value, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Asset? asset)
    {
        if ((!AssetRegistry.TryGetAsset(value, out asset) && !AssetRegistry.TryGetAsset(value + "/", out asset))
            || !ReferenceEquals(asset.Package, this)
            || asset.FolderLinkMountId != Guid.Empty
            || asset.IsLinkMountRoot)
        {
            asset = null;
            return false;
        }

        return true;
    }

    /** True if another use is the same asset, a folder containing it, or (for a folder) something inside it. */
    private static bool IsUsedThrough(string address, List<string> otherAddresses)
    {
        foreach (var other in otherAddresses)
        {
            if (string.Equals(other, address, StringComparison.OrdinalIgnoreCase)
                || (other.EndsWith('/') && address.StartsWith(other, StringComparison.OrdinalIgnoreCase))
                || (address.EndsWith('/') && other.StartsWith(address, StringComparison.OrdinalIgnoreCase)))
                return true;
        }

        return false;
    }

    private static IEnumerable<string> StringValuesOf(Symbol symbol)
    {
        foreach (var inputDefinition in symbol.InputDefinitions)
        {
            if (inputDefinition.DefaultValue is InputValue<string> { Value: { Length: > 0 } defaultValue })
                yield return defaultValue;
        }

        foreach (var child in symbol.Children.Values)
        {
            foreach (var input in child.Inputs.Values)
            {
                if (!input.IsDefault && input.Value is InputValue<string> { Value: { Length: > 0 } value })
                    yield return value;
            }
        }
    }

    private static bool FilesAreEqual(string pathA, string pathB)
    {
        var infoA = new FileInfo(pathA);
        var infoB = new FileInfo(pathB);
        return infoA.Length == infoB.Length && File.ReadAllBytes(pathA).AsSpan().SequenceEqual(File.ReadAllBytes(pathB));
    }

    private void MoveFiles(List<MovedFile> files, EditableSymbolProject target, bool toTarget)
    {
        if (files.Count == 0)
            return;

        MarkAsSaving();
        target.MarkAsSaving();
        try
        {
            foreach (var file in files)
            {
                var (from, to, content) = toTarget
                                              ? (file.SourcePath, file.TargetPath, file.NewCode)
                                              : (file.TargetPath, file.SourcePath, file.OriginalCode);
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.WriteAllText(to, content, file.HasByteOrderMark ? _utf8WithBom : _utf8WithoutBom);
                if (File.Exists(from))
                    File.Delete(from);
                DeleteFolderIfEmpty(Path.GetDirectoryName(from)!, toTarget ? Folder : target.Folder);
            }
        }
        finally
        {
            target.UnmarkAsSaving();
            UnmarkAsSaving();
        }
    }

    /** Removes the folders a moved file leaves empty, up to (not including) the project folder. Best effort only. */
    private static void DeleteFolderIfEmpty(string folder, string projectFolder)
    {
        var root = Path.GetFullPath(projectFolder);
        var current = Path.GetFullPath(folder);
        try
        {
            while (current.Length > root.Length && Directory.Exists(current) && !Directory.EnumerateFileSystemEntries(current).Any())
            {
                Directory.Delete(current);
                current = Path.GetDirectoryName(current)!;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // An Explorer window or a sync client holding the folder must not fail the move
            Log.Debug($"Could not remove the empty folder {current}: {e.Message}");
        }
    }

    /// <summary>
    /// Replaces each old namespace where it appears as a whole namespace or namespace prefix: in the namespace
    /// declaration, usings and qualified names, but not in "Foo.Old.Name" or "OldNameExtras".
    /// </summary>
    private static string RewriteNamespaces(string code, List<(string OldNamespace, string NewNamespace)> namespaceChanges)
    {
        foreach (var (oldNamespace, newNamespace) in namespaceChanges)
            code = Regex.Replace(code, @"(?<![\w.])" + Regex.Escape(oldNamespace) + @"(?!\w)", newNamespace.Replace("$", "$$"));

        return code;
    }

    private static string FirstLines(string? text, int count)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var lines = text.Split('\n');
        return lines.Length <= count ? text : string.Join('\n', lines.Take(count)) + "\n…";
    }

    private readonly record struct MovedOperator(Guid SymbolId, string Name, string SourcePath, string OriginalCode, string OldCodeNamespace,
                                                 string NewCodeNamespace);

    private readonly record struct MovedFile(string SourcePath, string TargetPath, string OriginalCode, string NewCode, bool HasByteOrderMark);

    private const int MaxReportedLines = 8;
    private static readonly Regex _namespaceWithAtSign = new(@"namespace +[\w\d.]*@[\w\d.@]*;", RegexOptions.Singleline);
    private static readonly UTF8Encoding _utf8WithBom = new(encoderShouldEmitUTF8Identifier: true);
    private static readonly UTF8Encoding _utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);
}
