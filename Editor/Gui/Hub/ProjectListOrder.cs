#nullable enable
using ImGuiNET;
using T3.Core.Model;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.UiModel;

namespace T3.Editor.Gui.Hub;

/// <summary>A named, collapsible section of the project list. Members are stored by package id.</summary>
public sealed class ProjectGroup
{
    public Guid Id = Guid.NewGuid();
    public string Name = string.Empty;
    public bool IsCollapsed;
    public List<Guid> ProjectIds = [];
}

/// <summary>
/// Order of the project list: most recently used first, split into the user's groups once there are any.
/// </summary>
/// <remarks>
/// The sorted list is rebuilt when projects or groups change, and every few seconds to pick up saves, so
/// drawing the list each frame costs no sorting or allocation.
/// </remarks>
internal static class ProjectListOrder
{
    internal static IReadOnlyList<EditableSymbolProject> SortedProjects => _sortedProjects;

    internal static List<ProjectGroup> Groups => UserSettings.Config.ProjectGroups;

    /** Until the user makes a group, the list stays flat. */
    internal static bool IsGrouping => Groups.Count > 0;

    internal static void Refresh()
    {
        var projects = EditableSymbolProject.AllProjects;
        var now = ImGui.GetTime();
        if (!_isDirty && ReferenceEquals(projects, _lastProjects) && now - _lastRefreshTime < RefreshIntervalSec)
            return;

        _isDirty = false;
        _lastProjects = projects;
        _lastRefreshTime = now;

        _sortedProjects.Clear();
        foreach (var project in projects)
        {
            _sortedProjects.Add(project);
        }

        _sortedProjects.Sort(_compareByRecentUse);

        var groups = Groups;
        _groupIndexByProjectId.Clear();
        for (var groupIndex = 0; groupIndex < groups.Count; groupIndex++)
        {
            foreach (var projectId in groups[groupIndex].ProjectIds)
            {
                _groupIndexByProjectId.TryAdd(projectId, groupIndex);
            }
        }

        _groupTitles.Clear();
        _projectCountLabels.Clear();
        for (var groupIndex = 0; groupIndex < groups.Count; groupIndex++)
        {
            var count = 0;
            foreach (var project in _sortedProjects)
            {
                if (GetGroupIndex(project.Id) == groupIndex)
                    count++;
            }

            _groupTitles.Add(groups[groupIndex].Name.ToUpperInvariant());
            _projectCountLabels.Add(count.ToString());
        }
    }

    /** -1 for a project in no group. */
    internal static int GetGroupIndex(Guid projectId)
    {
        return _groupIndexByProjectId.TryGetValue(projectId, out var groupIndex) ? groupIndex : -1;
    }

    /** The group's name in capitals, as the header shows it. */
    internal static string GetGroupTitle(int groupIndex)
    {
        return groupIndex < _groupTitles.Count ? _groupTitles[groupIndex] : string.Empty;
    }

    internal static string GetProjectCountLabel(int groupIndex)
    {
        return groupIndex < _projectCountLabels.Count ? _projectCountLabels[groupIndex] : string.Empty;
    }

    /// <summary>Records that the user opened a project, which moves it to the top of the list.</summary>
    internal static void RecordOpened(SymbolPackage package)
    {
        var projectId = package.Id;
        if (projectId == Guid.Empty)
            return;

        UserSettings.Config.ProjectOpenTimes[projectId] = DateTime.UtcNow;
        _isDirty = true;
    }

    /** Pass -1 to take the project out of every group. */
    internal static void MoveProjectToGroup(Guid projectId, int groupIndex)
    {
        var groups = Groups;
        foreach (var group in groups)
        {
            group.ProjectIds.Remove(projectId);
        }

        if (groupIndex >= 0 && groupIndex < groups.Count)
            groups[groupIndex].ProjectIds.Add(projectId);

        SaveChanges();
    }

    /// <summary>Appends a group with a name not used yet and returns it.</summary>
    internal static ProjectGroup AddGroup()
    {
        var name = NewGroupName;
        for (var number = 2; HasGroupNamed(name); number++)
        {
            name = $"{NewGroupName} {number}";
        }

        var group = new ProjectGroup { Name = name };
        Groups.Add(group);
        SaveChanges();
        return group;
    }

    /** Its projects become ungrouped. */
    internal static void RemoveGroup(int groupIndex)
    {
        if (groupIndex < 0 || groupIndex >= Groups.Count)
            return;

        Groups.RemoveAt(groupIndex);
        SaveChanges();
    }

    /** Swaps two groups while one is dragged; <see cref="SaveGroupOrder"/> stores the result when the drag ends. */
    internal static void SwapGroups(int groupIndexA, int groupIndexB)
    {
        var groups = Groups;
        (groups[groupIndexA], groups[groupIndexB]) = (groups[groupIndexB], groups[groupIndexA]);
        _isDirty = true;
    }

    internal static void SaveGroupOrder()
    {
        SaveChanges();
    }

    /** An empty name keeps the old one. */
    internal static void RenameGroup(ProjectGroup group, string name)
    {
        var trimmedName = name.Trim();
        if (trimmedName.Length == 0 || trimmedName == group.Name)
            return;

        group.Name = trimmedName;
        SaveChanges();
    }

    private static void SaveChanges()
    {
        _isDirty = true;
        UserSettings.Save();
    }

    private static bool HasGroupNamed(string name)
    {
        foreach (var group in Groups)
        {
            if (string.Equals(group.Name, name, StringComparison.CurrentCultureIgnoreCase))
                return true;
        }

        return false;
    }

    private static int CompareByRecentUse(EditableSymbolProject a, EditableSymbolProject b)
    {
        var result = GetLastUsedTime(b).CompareTo(GetLastUsedTime(a));
        return result != 0 ? result : CompareByTitle(a, b);
    }

    /** Opening and saving both count as use; projects never opened since this was recorded fall back to their save time. */
    private static DateTime GetLastUsedTime(EditableSymbolProject project)
    {
        var savedAt = project.CsProjectFile.ModifiedAt;
        return UserSettings.Config.ProjectOpenTimes.TryGetValue(project.Id, out var openedAt) && openedAt > savedAt
                   ? openedAt
                   : savedAt;
    }

    private static int CompareByTitle(EditableSymbolProject a, EditableSymbolProject b)
    {
        return string.Compare(GetTitle(a), GetTitle(b), StringComparison.CurrentCultureIgnoreCase);
    }

    /** Matches the name shown in the list row. */
    private static string GetTitle(EditableSymbolProject project)
    {
        var title = project.CsProjectFile.Title;
        return string.IsNullOrEmpty(title) ? project.DisplayName : title;
    }

    private const double RefreshIntervalSec = 5;
    private const string NewGroupName = "New Group";

    private static readonly List<EditableSymbolProject> _sortedProjects = [];
    private static readonly Dictionary<Guid, int> _groupIndexByProjectId = new();
    private static readonly List<string> _groupTitles = [];
    private static readonly List<string> _projectCountLabels = [];
    private static readonly Comparison<EditableSymbolProject> _compareByRecentUse = CompareByRecentUse;
    private static IEnumerable<EditableSymbolProject>? _lastProjects;
    private static double _lastRefreshTime = double.NegativeInfinity;
    private static bool _isDirty = true;
}
