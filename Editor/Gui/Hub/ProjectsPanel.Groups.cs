#nullable enable
using ImGuiNET;
using T3.Core.Utils;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.Gui.Window;
using T3.Editor.UiModel;

namespace T3.Editor.Gui.Hub;

/// <summary>
/// Grouping of the project list: collapsible group headers that are reordered by dragging their grip, and moving
/// projects between groups by dragging them onto a header or with the context menu.
/// </summary>
internal static partial class ProjectsPanel
{
    private static void DrawProjectList(GraphWindow window)
    {
        ProjectListOrder.Refresh();
        var projects = ProjectListOrder.SortedProjects;

        if (!ProjectListOrder.IsGrouping)
        {
            for (var index = 0; index < projects.Count; index++)
            {
                DrawProjectItem(window, projects[index]);
            }

            return;
        }

        for (var index = 0; index < projects.Count; index++)
        {
            if (ProjectListOrder.GetGroupIndex(projects[index].Id) < 0)
                DrawProjectItem(window, projects[index]);
        }

        var groups = ProjectListOrder.Groups;
        var isReordering = _reorderedGroupId != Guid.Empty;
        _groupIndexToRemove = -1;
        _groupHeaderTops.Clear();

        if (isReordering)
            KeepDraggedHeaderInPlace();

        for (var groupIndex = 0; groupIndex < groups.Count; groupIndex++)
        {
            var group = groups[groupIndex];
            DrawGroupHeader(group, groupIndex);

            // All groups are drawn collapsed while one is reordered, so the headers are evenly spaced.
            if (group.IsCollapsed || isReordering)
                continue;

            for (var index = 0; index < projects.Count; index++)
            {
                if (ProjectListOrder.GetGroupIndex(projects[index].Id) == groupIndex)
                    DrawProjectItem(window, projects[index]);
            }
        }

        // Applied after drawing so every header of this frame keeps a stable index.
        if (isReordering)
        {
            UpdateGroupReordering();
        }
        else if (_groupIndexToRemove >= 0)
        {
            ProjectListOrder.RemoveGroup(_groupIndexToRemove);
        }
    }

    /// <summary>
    /// Collapsing the groups above the dragged header would pull it up, away from the mouse. A gap above the
    /// headers of the height they lost keeps it where the drag started.
    /// </summary>
    private static void KeepDraggedHeaderInPlace()
    {
        var headersTop = ImGui.GetCursorScreenPos();
        var collapsedRowTop = headersTop.Y + GroupHeaderSpaceAbove + _reorderStartIndex * GroupHeaderStride;
        var gap = _reorderStartRowTop - collapsedRowTop;
        if (gap > 0)
            ImGui.SetCursorScreenPos(new Vector2(headersTop.X, headersTop.Y + gap));
    }

    /// <summary>
    /// Swaps the dragged group with a neighbour once the mouse is half a row past it. Driven by the mouse
    /// position, not the drag distance, so the header stays under the pointer.
    /// </summary>
    private static void UpdateGroupReordering()
    {
        var groups = ProjectListOrder.Groups;
        var draggedIndex = -1;
        for (var index = 0; index < groups.Count; index++)
        {
            if (groups[index].Id == _reorderedGroupId)
            {
                draggedIndex = index;
                break;
            }
        }

        if (draggedIndex < 0 || draggedIndex >= _groupHeaderTops.Count || !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            _reorderedGroupId = Guid.Empty;
            ProjectListOrder.SaveGroupOrder();
            return;
        }

        var stride = GroupHeaderStride;
        var wantedCenter = ImGui.GetMousePos().Y - _reorderGrabOffset;
        var currentCenter = _groupHeaderTops[draggedIndex] + FormInputs.ListRowHeight / 2;
        if (draggedIndex > 0 && wantedCenter < currentCenter - stride / 2)
        {
            ProjectListOrder.SwapGroups(draggedIndex, draggedIndex - 1);
        }
        else if (draggedIndex < groups.Count - 1 && wantedCenter > currentCenter + stride / 2)
        {
            ProjectListOrder.SwapGroups(draggedIndex, draggedIndex + 1);
        }
    }

    /// <summary>
    /// Where a header is drawn: the dragged one follows the mouse within the list, the others glide to their
    /// slot after a swap. Hit testing keeps using the layout position.
    /// </summary>
    private static float GetHeaderDrawTop(Guid groupId, float layoutTop)
    {
        float top;
        if (_reorderedGroupId == Guid.Empty)
        {
            top = layoutTop;
        }
        else if (groupId == _reorderedGroupId)
        {
            top = ImGui.GetMousePos().Y - _reorderGrabOffset - FormInputs.ListRowHeight / 2;
            if (_groupHeaderTops.Count > 0)
                top = Math.Clamp(top, _groupHeaderTops[0], MathF.Max(_groupHeaderTops[0], _lastHeaderTop));
        }
        else
        {
            var blend = MathF.Min(1, ImGui.GetIO().DeltaTime * HeaderGlideSpeed);
            top = _headerDrawTops.TryGetValue(groupId, out var previousTop)
                      ? previousTop + (layoutTop - previousTop) * blend
                      : layoutTop;
        }

        _headerDrawTops[groupId] = top;
        return MathF.Floor(top);
    }

    /** Vertical space above each header row, from <see cref="FormInputs.AddVerticalSpace"/> and item spacing. */
    private static float GroupHeaderSpaceAbove => 2 * T3Ui.UiScaleFactor + ImGui.GetStyle().ItemSpacing.Y;

    /** Distance between two collapsed headers. */
    private static float GroupHeaderStride => GroupHeaderSpaceAbove + FormInputs.ListRowHeight + ImGui.GetStyle().ItemSpacing.Y;

    /// <summary>
    /// A compact header: chevron in the row's left margin, the title in small capitals lined up with the project
    /// names, and a background and drag grip only on hover.
    /// </summary>
    private static void DrawGroupHeader(ProjectGroup group, int groupIndex)
    {
        var scale = T3Ui.UiScaleFactor;
        var drawList = ImGui.GetWindowDrawList();
        var rowHeight = FormInputs.ListRowHeight;
        var gripWidth = FormInputs.ListRowGripWidth;

        ImGui.PushID(group.Id.GetHashCode());
        FormInputs.AddVerticalSpace(2);

        var layoutMin = ImGui.GetCursorScreenPos().Floor();
        var layoutMax = layoutMin + new Vector2(ProjectItemSize.X, rowHeight).Floor();
        _groupHeaderTops.Add(layoutMin.Y);
        if (groupIndex == ProjectListOrder.Groups.Count - 1)
            _lastHeaderTop = layoutMin.Y;

        var isRenaming = _renamingGroupId == group.Id;

        // Releasing a reorder drag over the title also reports a click, which must not collapse the group.
        ImGui.SetNextItemAllowOverlap();
        if (ImGui.InvisibleButton("##header", new Vector2(layoutMax.X - layoutMin.X - gripWidth, rowHeight))
            && !isRenaming
            && _reorderedGroupId == Guid.Empty)
        {
            group.IsCollapsed = !group.IsCollapsed;
        }

        var isTitlePressed = ImGui.IsItemActive();
        ImGui.OpenPopupOnItemClick(GroupContextMenuId, ImGuiPopupFlags.MouseButtonRight);

        ImGui.SameLine(0, 0);
        ImGui.InvisibleButton("##grip", new Vector2(gripWidth, rowHeight));
        var isGripPressed = ImGui.IsItemActive();
        if (ImGui.IsItemHovered() || isGripPressed)
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNS);

        // The whole header starts a reorder, not just the grip.
        if (_reorderedGroupId == Guid.Empty
            && !isRenaming
            && (isTitlePressed || isGripPressed)
            && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
        {
            _reorderedGroupId = group.Id;
            _reorderStartIndex = groupIndex;
            _reorderStartRowTop = layoutMin.Y;
            _reorderGrabOffset = ImGui.GetMousePos().Y - (layoutMin.Y + rowHeight / 2);
        }

        var isDragged = _reorderedGroupId == group.Id;
        var drawTop = GetHeaderDrawTop(group.Id, layoutMin.Y);
        var rowMin = new Vector2(layoutMin.X, drawTop);
        var rowMax = new Vector2(layoutMax.X, drawTop + rowHeight);

        var isHovered = _reorderedGroupId == Guid.Empty
                        && ImGui.IsMouseHoveringRect(rowMin, rowMax)
                        && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        var isProjectDropTarget = _draggedProjectId != Guid.Empty && isHovered;
        if (isProjectDropTarget)
            _projectDropGroupIndex = groupIndex;

        if (isDragged || isProjectDropTarget)
        {
            drawList.AddRectFilled(rowMin, rowMax, UiColors.BackgroundActive.Fade(0.4f), 4 * scale);
        }
        else if (isHovered)
        {
            drawList.AddRectFilled(rowMin, rowMax, UiColors.ForegroundFull.Fade(0.05f), 4 * scale);
        }

        if (isHovered || isDragged)
        {
            var gripPos = new Vector2(rowMax.X - gripWidth + (gripWidth - Icons.FontSize) / 2,
                                      rowMin.Y + (rowHeight - Icons.FontSize) / 2).Floor();
            Icons.DrawIconAtScreenPosition(Icon.DragIndicator, gripPos, drawList, isDragged ? UiColors.Text : UiColors.TextMuted);
        }

        var textX = rowMin.X + ProjectTitleIndent;
        var iconPos = new Vector2(textX - Icons.FontSize - 2 * scale, rowMin.Y + (rowHeight - Icons.FontSize) / 2).Floor();
        Icons.DrawIconAtScreenPosition(group.IsCollapsed ? Icon.ChevronRight : Icon.ChevronDown, iconPos, drawList, UiColors.TextMuted);

        if (isRenaming)
        {
            DrawGroupNameInput(group, new Vector2(textX, layoutMin.Y), layoutMax.X - textX - gripWidth, rowHeight);

            // Back to the row's bottom edge; the native ImGui build aborts when SetCursorScreenPos isn't followed by an item.
            ImGui.SetCursorScreenPos(new Vector2(layoutMin.X, layoutMax.Y));
            ImGui.Dummy(Vector2.Zero);
        }
        else
        {
            var font = Fonts.FontSmall;
            var title = ProjectListOrder.GetGroupTitle(groupIndex);
            var textPos = new Vector2(textX, rowMin.Y + (rowHeight - font.FontSize) / 2).Floor();
            drawList.AddText(font, font.FontSize, textPos, UiColors.TextMuted, title);

            var titleWidth = font.CalcTextSizeA(font.FontSize, float.MaxValue, 0, title).X;
            drawList.AddText(font, font.FontSize, textPos + new Vector2(MathF.Round(titleWidth + 4 * scale), 0),
                             UiColors.TextMuted.Fade(0.5f), ProjectListOrder.GetProjectCountLabel(groupIndex));
        }

        DrawGroupContextMenu(group, groupIndex);
        ImGui.PopID();
    }

    /** Inline name editing; Enter or clicking elsewhere applies it, Escape keeps the old name. */
    private static void DrawGroupNameInput(ProjectGroup group, Vector2 position, float width, float rowHeight)
    {
        ImGui.SetCursorScreenPos(new Vector2(position.X, position.Y + (rowHeight - ImGui.GetFrameHeight()) / 2).Floor());
        if (_focusGroupNameInput)
        {
            ImGui.SetKeyboardFocusHere();
            _focusGroupNameInput = false;
        }

        ImGui.SetNextItemWidth(width);
        ImGui.InputText("##groupName", ref _groupNameBuffer, 64, ImGuiInputTextFlags.AutoSelectAll);
        if (!ImGui.IsItemDeactivated())
            return;

        if (!ImGui.IsKeyPressed(ImGuiKey.Escape))
            ProjectListOrder.RenameGroup(group, _groupNameBuffer);

        _renamingGroupId = Guid.Empty;
    }

    private static void StartRenamingGroup(ProjectGroup group)
    {
        _renamingGroupId = group.Id;
        _groupNameBuffer = group.Name;
        _focusGroupNameInput = true;
    }

    private static void DrawGroupContextMenu(ProjectGroup group, int groupIndex)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(5, 5) * T3Ui.UiScaleFactor);
        if (ImGui.BeginPopup(GroupContextMenuId))
        {
            CustomComponents.DrawMenuGroupLabel("Group", alignWithIconColumn: false);
            if (CustomComponents.DrawMenuItem(_renameGroupId, "Rename", reserveIconColumn: false))
                StartRenamingGroup(group);

            if (CustomComponents.DrawMenuItem(_deleteGroupId, "Delete Group", reserveIconColumn: false))
                _groupIndexToRemove = groupIndex;

            CustomComponents.TooltipForLastItem("Its projects stay in the list without a group.");
            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
    }

    /** Items of the "Move to Group" submenu in a project's context menu. */
    private static void DrawMoveToGroupItems(Guid projectId)
    {
        var groups = ProjectListOrder.Groups;
        var currentGroupIndex = ProjectListOrder.GetGroupIndex(projectId);

        for (var groupIndex = 0; groupIndex < groups.Count; groupIndex++)
        {
            if (CustomComponents.DrawMenuItem(_groupItemBaseId + groupIndex, groups[groupIndex].Name,
                                              isChecked: groupIndex == currentGroupIndex, reserveIconColumn: false))
            {
                ProjectListOrder.MoveProjectToGroup(projectId, groupIndex);
            }
        }

        if (groups.Count > 0)
        {
            ImGui.Separator();
            if (CustomComponents.DrawMenuItem(_noGroupId, "No Group", isChecked: currentGroupIndex < 0, reserveIconColumn: false))
                ProjectListOrder.MoveProjectToGroup(projectId, -1);
        }

        if (CustomComponents.DrawMenuItem(_newGroupId, "New Group...", reserveIconColumn: false))
        {
            var group = ProjectListOrder.AddGroup();
            ProjectListOrder.MoveProjectToGroup(projectId, groups.Count - 1);
            StartRenamingGroup(group);
        }
    }

    /** Called right after a project row's button: starts dragging the project toward a group header. */
    private static void HandleProjectDragSource(EditorSymbolPackage package, string title)
    {
        if (!ProjectListOrder.IsGrouping || !ImGui.IsItemActive() || !ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            return;

        _draggedProjectId = package.Id;
        _draggedProjectTitle = title;
    }

    /** Called once after the list: drops a dragged project on the header under the mouse. */
    private static void CompleteProjectDrag()
    {
        if (_draggedProjectId == Guid.Empty)
            return;

        if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            ImGui.BeginTooltip();
            ImGui.TextUnformatted(_draggedProjectTitle);
            ImGui.EndTooltip();
        }
        else
        {
            if (_projectDropGroupIndex >= 0)
                ProjectListOrder.MoveProjectToGroup(_draggedProjectId, _projectDropGroupIndex);

            _draggedProjectId = Guid.Empty;
            _draggedProjectTitle = string.Empty;
        }

        _projectDropGroupIndex = -1;
    }

    /** How fast headers glide to their new slot after a swap, as the share of the distance per second. */
    private const float HeaderGlideSpeed = 18;
    private const string GroupContextMenuId = "project_group_context_menu";

    private static Guid _draggedProjectId;
    private static string _draggedProjectTitle = string.Empty;
    private static int _projectDropGroupIndex = -1;
    private static Guid _reorderedGroupId;
    private static int _reorderStartIndex;
    private static float _reorderStartRowTop;
    private static float _reorderGrabOffset;
    private static float _lastHeaderTop;
    private static readonly List<float> _groupHeaderTops = [];
    private static readonly Dictionary<Guid, float> _headerDrawTops = new();
    private static int _groupIndexToRemove = -1;
    private static Guid _renamingGroupId;
    private static string _groupNameBuffer = string.Empty;
    private static bool _focusGroupNameInput;

    private static readonly int _moveToGroupId = nameof(_moveToGroupId).GetHashCode();
    private static readonly int _noGroupId = nameof(_noGroupId).GetHashCode();
    private static readonly int _newGroupId = nameof(_newGroupId).GetHashCode();
    private static readonly int _groupItemBaseId = nameof(_groupItemBaseId).GetHashCode();
    private static readonly int _renameGroupId = nameof(_renameGroupId).GetHashCode();
    private static readonly int _deleteGroupId = nameof(_deleteGroupId).GetHashCode();
}
