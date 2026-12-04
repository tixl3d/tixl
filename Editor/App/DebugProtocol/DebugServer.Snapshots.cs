#nullable enable
using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json.Linq;
using T3.Core.Operator;
using T3.Editor.Gui.Interaction.Variations;
using T3.Editor.Gui.Interaction.Variations.Model;
using T3.Editor.Skills.Ui;
using T3.Editor.UiModel;
using T3.Editor.UiModel.Commands;
using T3.Editor.UiModel.Commands.Graph;
using T3.Editor.UiModel.ProjectHandling;

namespace T3.Editor.App.DebugProtocol;

/// <summary>
/// Snapshot control of the focused composition, and the SkillQuest content sync that depends on it:
/// a level's solution is the single snapshot of its symbol.
/// </summary>
internal static partial class DebugServer
{
    private static void HandleSetSnapshotEnabled(JObject request, RequestContext context)
    {
        if (!TryGetFocusedComposition(context, out var composition))
            return;

        if (request["childIds"] is not JArray idTokens || idTokens.Count == 0)
        {
            context.SendError("MISSING_PARAM", "setSnapshotEnabled requires 'childIds'");
            return;
        }

        var compositionUi = composition.GetSymbolUi();
        var childUis = new List<SymbolUi.Child>(idTokens.Count);
        foreach (var idToken in idTokens)
        {
            if (!Guid.TryParse(idToken.Value<string>(), out var childId)
                || !compositionUi.ChildUis.TryGetValue(childId, out var childUi))
            {
                context.SendError("NOT_FOUND", $"Unknown childId '{idToken}'");
                return;
            }

            childUis.Add(childUi);
        }

        var enabled = request["enabled"]?.Value<bool>() ?? true;
        UndoRedoStack.AddAndExecute(new ChangeSnapshotEnabledCommand(composition.Symbol.Id, childUis, enabled));
        context.SendOk(new JObject { ["enabled"] = enabled, ["count"] = childUis.Count });
    }

    private static void HandleSaveSnapshot(JObject request, RequestContext context)
    {
        if (!TryGetSnapshotPool(context, out _, out var pool))
            return;

        if (request["replaceExisting"]?.Value<bool>() ?? false)
        {
            var existing = new List<Variation>();
            foreach (var variation in pool.UserVariations)
            {
                if (variation.IsSnapshot)
                    existing.Add(variation);
            }

            if (existing.Count > 0)
                pool.DeleteVariations(existing);
        }

        var snapshot = VariationHandling.CreateOrUpdateSnapshotVariation();
        if (snapshot == null)
        {
            context.SendError("SNAPSHOT_FAILED", "Nothing to capture: enable ops with setSnapshotEnabled first");
            return;
        }

        var title = request["title"]?.Value<string>();
        if (!string.IsNullOrEmpty(title))
        {
            snapshot.Title = title;
            pool.SaveVariationsToFile();
        }

        context.SendOk(DescribeVariation(snapshot));
    }

    private static void HandleGetSnapshots(RequestContext context)
    {
        if (!TryGetFocusedComposition(context, out var composition))
            return;

        var pool = VariationHandling.GetOrLoadVariations(composition.Symbol.Id);
        var snapshots = new JArray();
        foreach (var variation in pool.AllVariations)
        {
            if (variation.IsSnapshot)
                snapshots.Add(DescribeVariation(variation));
        }

        var enabledChildIds = new JArray();
        foreach (var childUi in composition.GetSymbolUi().ChildUis.Values)
        {
            if (childUi.EnabledForSnapshots)
                enabledChildIds.Add(childUi.Id.ToString());
        }

        context.SendOk(new JObject { ["snapshots"] = snapshots, ["enabledChildIds"] = enabledChildIds });
    }

    private static void HandleApplySnapshot(JObject request, RequestContext context)
    {
        if (!TryGetFocusedComposition(context, out var composition))
            return;

        var idOrTitle = request["snapshot"]?.Value<string>();
        if (string.IsNullOrEmpty(idOrTitle))
        {
            context.SendError("MISSING_PARAM", "applySnapshot requires 'snapshot' (id or title)");
            return;
        }

        var pool = VariationHandling.GetOrLoadVariations(composition.Symbol.Id);
        foreach (var variation in pool.AllVariations)
        {
            if (!variation.IsSnapshot)
                continue;

            if (variation.Id.ToString() != idOrTitle && !string.Equals(variation.Title, idOrTitle, StringComparison.OrdinalIgnoreCase))
                continue;

            pool.Apply(composition, variation);
            context.SendOk(DescribeVariation(variation));
            return;
        }

        context.SendError("NOT_FOUND", $"No snapshot '{idOrTitle}' in {composition.Symbol.Name}");
    }

    private static void HandleSyncSkillQuest(JObject request, RequestContext context)
    {
        var direction = request["direction"]?.Value<string>();
        switch (direction)
        {
            case "import":
                SkillQuestStructureSync.ImportFromRepository();
                break;

            case "export":
                SkillQuestStructureSync.ExportToRepository();
                break;

            default:
                context.SendError("INVALID_PARAM", "direction must be 'import' or 'export'");
                return;
        }

        // The sync reports what it did, and why it skipped something, as log lines only.
        context.SendOk(new JObject { ["direction"] = direction });
    }

    private static bool TryGetFocusedComposition(RequestContext context, [NotNullWhen(true)] out Instance? composition)
    {
        composition = ProjectView.Focused?.CompositionInstance;
        if (composition != null)
            return true;

        context.SendError("NO_COMPOSITION", "No composition focused");
        return false;
    }

    /** Snapshots are captured through the pool the editor resolved for the focused composition in its last frame. */
    private static bool TryGetSnapshotPool(RequestContext context, [NotNullWhen(true)] out Instance? composition,
                                           [NotNullWhen(true)] out SymbolVariationPool? pool)
    {
        pool = null;
        if (!TryGetFocusedComposition(context, out composition))
            return false;

        pool = VariationHandling.ActivePoolForSnapshots;
        if (pool != null && VariationHandling.ActiveInstanceForSnapshots == composition)
            return true;

        pool = null;
        context.SendError("SNAPSHOTS_NOT_READY",
                          "The focused composition has no snapshot pool yet (pumpFrames after openProject), or it is a Lib symbol");
        return false;
    }

    private static JObject DescribeVariation(Variation variation)
    {
        var parameterCount = 0;
        var childIds = new JArray();
        foreach (var (childId, parameters) in variation.ParameterSetsForChildIds)
        {
            childIds.Add(childId.ToString());
            parameterCount += parameters.Count;
        }

        return new JObject
                   {
                       ["id"] = variation.Id.ToString(),
                       ["title"] = variation.Title,
                       ["activationIndex"] = variation.ActivationIndex,
                       ["childIds"] = childIds,
                       ["parameterCount"] = parameterCount,
                   };
    }
}
