#nullable enable
using System.Diagnostics;
using ImGuiNET;
using T3.Core.DataTypes;
using T3.Core.Rendering;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Interaction.Camera;
using T3.Editor.Gui.Interaction.TransformGizmos;
using T3.Editor.Gui.Windows;
using T3.Editor.Gui.OutputUi.Previews;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;

namespace T3.Editor.Gui.OutputUi.GeometryViews;

/// <summary>
/// Output view for <see cref="Geometry"/>: renders polygons like [GeometryToMesh] into [VisualizeMesh] and curves
/// like [CurvesToPoints] into [DrawLines]. A sidebar (see <see cref="PreviewSidebar"/>) lists points, vertices, edges,
/// primitives or parts with their attributes, or shows counts, bounds and attributes. Rows selected in the table are
/// highlighted on the render, and the hovered row's element too. The text is rebuilt only when the geometry changes.
/// </summary>
/// <remarks>
/// One output UI serves every view of the output (output windows, graph background, thumbnails), so the table,
/// selection and measured layout are kept per view. Which segment the sidebar shows is a preference shared by all.
/// </remarks>
internal sealed class GeometryOutputUi : OutputUi<Geometry>
{
    /** Everything the element under the mouse depends on. */
    private readonly record struct PickSearch(Geometry Geometry, int Version, UnifiedGeometryTableModel.Domains Domain, Matrix4x4 WorldToClip,
                                              Vector2 ViewMin, Vector2 ViewMax, Vector2 Mouse);

    /** What one view of the output shows and has measured. */
    private sealed class View
    {
        public View()
        {
            Sidebar = new PreviewSidebar(_sidebarState);
            IsSelectedRow = row => TableView.IsSelected(row);
            IsHoveredRow = row => row == TableView.HoveredRow;
        }

        public readonly PreviewSidebar Sidebar;
        public readonly string?[] Counts = new string?[Segments.Length];
        public readonly DomainAttributeNotes AttributeNotes = new(Segments.Length);
        public bool IsPresentingRender;

        /** Of the last render, for finding elements under the mouse. */
        public Matrix4x4 WorldToClip;
        public bool IsMousePressed;

        /** Not behind the graph, where clicks belong to the graph. */
        public bool IsInOutputWindow;
        public PickSearch LastPickSearch;
        public int LastPickedRow = -1;

        public readonly GeometryStatsPanel Panel = new();
        public readonly UnifiedGeometryTableModel Model = new();
        public readonly GeometryTableView TableView = new();
        public readonly GeometryElementPicking Picking = new();
        public readonly GeometryElementSubset SelectedSubset = new();
        public readonly GeometryElementSubset HoveredSubset = new();
        public readonly Func<int, bool> IsSelectedRow;
        public readonly Func<int, bool> IsHoveredRow;
        public UnifiedGeometryTableModel.Domains Domain = UnifiedGeometryTableModel.Domains.Points;
        public Geometry? LastGeometry;
        public int LastVersion;

        public string Summary = string.Empty;
        public string? SummaryHeadline;
        public int SummarySelectedCount = -1;
        public UnifiedGeometryTableModel.Domains SummaryDomain;
    }

    /** What the view drawn last presents, which is what the caller asks about right after drawing. */
    public override Type PresentedType => _lastView is { IsPresentingRender: true } ? typeof(Command) : Type;

    public override IOutputUi Clone()
    {
        return new GeometryOutputUi
                   {
                       OutputDefinition = OutputDefinition,
                       PosOnCanvas = PosOnCanvas,
                       Size = Size
                   };
    }

    protected override void Recompute(ISlot slot, EvaluationContext context, string viewId)
    {
        var view = GetView(viewId);
        view.IsPresentingRender = false;

        // The geometry is pulled through the preview, so it needn't be evaluated on its own first.
        if (slot is Slot<Geometry> geometrySlot && view.Sidebar.ShowsPreview && !PreviewLayout.IsCompactView())
        {
            view.Sidebar.BeginView(context);
            var previousOverlay = context.PreviewOverlay;
            view.IsInOutputWindow = previousOverlay.IsSet;
            context.PreviewOverlay = GetPreviewOverlay(view, previousOverlay);
            view.WorldToClip = context.WorldToCamera * context.CameraToClipSpace;
            view.IsPresentingRender = _preview.Render(geometrySlot, context);
            context.PreviewOverlay = previousOverlay;
            view.Sidebar.EndView(context);
            if (view.IsPresentingRender)
                return;
        }

        EvaluateWithoutGizmos(slot, context);
    }

    protected override void DrawTypedValue(ISlot slot, string viewId)
    {
        if (slot is not Slot<Geometry> typedSlot)
        {
            Debug.Assert(false);
            return;
        }

        var view = GetView(viewId);
        var geometry = typedSlot.Value;
        if (geometry == null)
        {
            view.LastGeometry = null;
            view.IsPresentingRender = false;
            CustomComponents.EmptyWindowMessage("No geometry");
            return;
        }

        if (!ReferenceEquals(geometry, view.LastGeometry) || geometry.Version != view.LastVersion)
        {
            view.LastGeometry = geometry;
            view.LastVersion = geometry.Version;
            RebuildStats(view.Panel, geometry);
            RebuildCounts(view.Counts, geometry);
            view.AttributeNotes.Update(geometry.Attributes, SegmentDomains);
        }

        if (PreviewLayout.IsCompactView())
        {
            view.IsPresentingRender = false;
            DrawStats(view.Panel, showHeadline: true);
            return;
        }

        var childId = slot.Parent.SymbolChildId;
        if (view.Picking.TryFollowDomain(slot.Parent, view.IsInOutputWindow, out var pickedDomain) && TryGetDomain(view.Sidebar.Selected, out _))
            _sidebarState.Selected = Array.IndexOf(SegmentDomains, pickedDomain);

        UpdateDomain(view, geometry, childId);
        var showsTable = view.Sidebar.IsOpen && TryGetDomain(view.Sidebar.Selected, out _);
        if (showsTable || view.TableView.SelectedCount > 0)
            view.Model.Update(geometry, view.Domain);

        if (view.IsPresentingRender)
        {
            DrawRendered(view, viewId);
            SelectionPlane.SelectedElements = view.TableView.SelectedCount > 0 ? view.SelectedSubset.Result : null;
        }

        var disabledMask = geometry.Parts.Length > 0 ? 0 : 1 << PartsSegment;
        if (!view.Sidebar.Begin(Segments, view.Counts, disabledMask,
                                markerCounts: view.AttributeNotes.CustomCounts, drawTooltipDetails: view.AttributeNotes.DrawList))
        {
            view.TableView.ClearHover();
            UpdateSummary(view);
            PreviewLayout.DrawSummary(view.Summary);
            UpdateDomain(view, geometry, childId);
            var closedDomain = SegmentDomains[view.Sidebar.Selected];
            var closedCount = UnifiedGeometryTableModel.GetRowCount(geometry, view.Domain);
            view.Picking.ReadPicks(view.TableView, closedDomain, closedCount);
            HandlePicking(view, geometry);
            view.Picking.WritePicks(view.TableView, closedDomain, closedCount);
            return;
        }

        // A segment picked in this frame shows its table right away
        if (UpdateDomain(view, geometry, childId))
            view.Model.Update(geometry, view.Domain);

        showsTable = TryGetDomain(view.Sidebar.Selected, out _);
        var shownDomain = SegmentDomains[view.Sidebar.Selected];
        var elementCount = UnifiedGeometryTableModel.GetRowCount(geometry, view.Domain);
        view.Picking.ReadPicks(view.TableView, shownDomain, elementCount);
        if (showsTable)
        {
            view.TableView.Draw(view.Model);
        }
        else
        {
            view.TableView.ClearHover();
            DrawStats(view.Panel, showHeadline: true);
        }

        view.Sidebar.End();
        HandlePicking(view, geometry);
        view.Picking.WritePicks(view.TableView, shownDomain, elementCount);
    }

    /// <summary>
    /// With the mouse scheme that keeps the left button free, elements of the domain picked in the sidebar's control can
    /// be hovered and selected in the view.
    /// </summary>
    private static void HandlePicking(View view, Geometry geometry)
    {
        var mouse = ImGui.GetMousePos();
        var io = ImGui.GetIO();
        if (UserSettings.Config.CameraMouseScheme != UserSettings.CameraMouseSchemes.Select
            || !view.IsPresentingRender
            || !view.IsInOutputWindow
            || !TryGetDomain(view.Sidebar.Selected, out _)
            || !TryGetRenderRect(view, out var viewRect)
            || !viewRect.Contains(mouse)
            || !ImGui.IsWindowHovered()
            || CameraInteraction.WasMouseClaimedByPanel
            || TransformGizmoHandling.IsHoveredOrDragged
            || io.KeyAlt
            || ImGui.IsMouseDown(ImGuiMouseButton.Right)
            || ImGui.IsMouseDown(ImGuiMouseButton.Middle))
        {
            view.IsMousePressed = false;
            return;
        }

        // Searching a million faces takes long enough to drop frames, so those are only searched on a click
        var canHover = geometry.VertexCount <= MaxVerticesForHover;
        if (canHover)
            view.TableView.SetHoveredRow(FindRowAt(view, geometry, viewRect, mouse));

        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            view.IsMousePressed = true;

        if (!view.IsMousePressed || !ImGui.IsMouseReleased(ImGuiMouseButton.Left))
            return;

        view.IsMousePressed = false;
        var clickThreshold = UserSettings.Config.ClickThreshold;
        if (io.MouseDragMaxDistanceSqr[(int)ImGuiMouseButton.Left] <= clickThreshold * clickThreshold)
            view.TableView.HandleElementClick(FindRowAt(view, geometry, viewRect, mouse));
    }

    /** Beside the sidebar, or the image on the output canvas while it is closed. */
    private static bool TryGetRenderRect(View view, out ImRect rect)
    {
        if (view.Sidebar.TryGetViewRect(out rect))
            return true;

        if (view.Sidebar.IsOpen || ImageOutputCanvas.Current is not { LastTexture: { IsDisposed: false } texture } canvas)
            return false;

        var min = canvas.TransformPosition(Vector2.Zero);
        var size = canvas.TransformDirection(new Vector2(texture.Description.Width, texture.Description.Height));
        rect = new ImRect(min, min + size);
        return true;
    }

    /** Searches again only when something changed since the last call. */
    private static int FindRowAt(View view, Geometry geometry, ImRect viewRect, Vector2 mouse)
    {
        var search = new PickSearch(geometry, geometry.Version, view.Domain, view.WorldToClip, viewRect.Min, viewRect.Max, mouse);
        if (search == view.LastPickSearch)
            return view.LastPickedRow;

        var picker = new GeometryPicker(geometry, view.WorldToClip, viewRect.Min, viewRect.GetSize(), mouse,
                                        PickRadius * T3Ui.UiScaleFactor, out var isValid);
        view.LastPickSearch = search;
        view.LastPickedRow = isValid ? picker.FindRow(view.Domain) : -1;
        return view.LastPickedRow;
    }

    /** Allocates only the first time a view shows this output; the set of view ids is small and fixed. */
    private View GetView(string viewId)
    {
        if (!_views.TryGetValue(viewId, out var view))
        {
            view = new View();
            _views[viewId] = view;
        }

        _lastView = view;
        return view;
    }

    /** Into the rectangle right of the sidebar while it is open, otherwise onto the output canvas as usual. */
    private void DrawRendered(View view, string viewId)
    {
        if (view.Sidebar.TryGetViewRect(out var viewRect))
        {
            _preview.DrawRenderedInRect(viewRect);
            return;
        }
        _preview.DrawRendered(viewId);
    }

    /// <summary>The table's selected and hovered elements as small geometries for the preview to highlight.</summary>
    private static PreviewOverlayState GetPreviewOverlay(View view, PreviewOverlayState state)
    {
        var geometry = view.LastGeometry;
        if (geometry == null)
            return state;

        var tableView = view.TableView;
        state.Selected = tableView.SelectedCount > 0
                             ? view.SelectedSubset.Update(geometry, view.Domain, tableView.SelectionVersion, view.IsSelectedRow)
                             : null;
        state.Hovered = tableView.HoveredRow >= 0 && TryGetDomain(view.Sidebar.Selected, out _)
                            ? view.HoveredSubset.Update(geometry, view.Domain, tableView.HoveredRow, view.IsHoveredRow)
                            : null;
        return state;
    }

    /// <returns>True when the shown domain changed.</returns>
    private static bool UpdateDomain(View view, Geometry geometry, Guid childId)
    {
        var changed = false;
        if (TryGetDomain(view.Sidebar.Selected, out var domain) && domain != view.Domain)
        {
            view.Domain = domain;
            changed = true;
        }

        view.TableView.SyncSelection(childId, (int)view.Domain, UnifiedGeometryTableModel.GetRowCount(geometry, view.Domain));
        return changed;
    }

    private static bool TryGetDomain(int segment, out UnifiedGeometryTableModel.Domains domain)
    {
        domain = segment switch
                     {
                         PointsSegment     => UnifiedGeometryTableModel.Domains.Points,
                         VerticesSegment   => UnifiedGeometryTableModel.Domains.Vertices,
                         EdgesSegment      => UnifiedGeometryTableModel.Domains.Edges,
                         PrimitivesSegment => UnifiedGeometryTableModel.Domains.Primitives,
                         _                 => UnifiedGeometryTableModel.Domains.Parts,
                     };
        return segment is >= PointsSegment and <= PartsSegment;
    }

    /** Element counts for the segments, rebuilt with the geometry. */
    private static void RebuildCounts(string?[] counts, Geometry geometry)
    {
        counts[PointsSegment] = PreviewSidebar.FormatCount(geometry.PointCount);
        counts[VerticesSegment] = PreviewSidebar.FormatCount(geometry.VertexCount);
        counts[EdgesSegment] = PreviewSidebar.FormatCount(geometry.Edges.Edges.Length);
        counts[PrimitivesSegment] = PreviewSidebar.FormatCount(geometry.PrimitiveCount);
        counts[PartsSegment] = PreviewSidebar.FormatCount(geometry.Parts.Length);
    }

    private static void DrawStats(GeometryStatsPanel panel, bool showHeadline)
    {
        ImGui.BeginChild("GeometryStats");
        ImGui.Indent(10 * T3Ui.UiScaleFactor);
        FormInputs.AddVerticalSpace(5);
        panel.Draw(showHeadline);
        ImGui.Unindent(10 * T3Ui.UiScaleFactor);
        ImGui.EndChild();
    }

    private static void RebuildStats(GeometryStatsPanel panel, Geometry geometry)
    {
        int polygonCount = 0, curveCount = 0, closedCurveCount = 0, triangleCount = 0;
        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            if (geometry.PrimitiveKind[primitive] == PrimitiveKinds.Curve)
            {
                curveCount++;
                if (geometry.PrimitiveClosed[primitive])
                    closedCurveCount++;

                continue;
            }

            polygonCount++;
            var vertices = geometry.GetPrimitiveVertexCount(primitive);
            if (vertices >= 3)
                triangleCount += vertices - 2;
        }

        var partCount = geometry.Parts.Length;
        var contents = polygonCount > 0 && curveCount > 0
                           ? $"{polygonCount:N0} polygons, {curveCount:N0} curves"
                           : curveCount > 0
                               ? $"{curveCount:N0} curves"
                               : polygonCount > 0
                                   ? $"{polygonCount:N0} polygons"
                                   : $"{geometry.PointCount:N0} points";
        panel.Clear(partCount > 1 ? $"{contents} in {partCount:N0} parts" : contents);

        panel.AddLine("Points", $"{geometry.PointCount:N0}", UiColors.Text);
        panel.AddLine("Vertices", $"{geometry.VertexCount:N0}", UiColors.Text);
        if (polygonCount > 0)
            panel.AddLine("Triangles", $"{triangleCount:N0}", UiColors.Text);

        if (curveCount > 0)
            panel.AddLine("Curves", $"{closedCurveCount:N0} of {curveCount:N0} closed", UiColors.Text);

        if (geometry.PointCount > 0)
        {
            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            foreach (var p in geometry.Positions)
            {
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }

            panel.AddLine("Size", GeometryStatsPanel.FormatSize(max - min), UiColors.Text);
            panel.AddLine("Bounds", GeometryStatsPanel.FormatBounds(min, max), UiColors.Text);
        }

        if (polygonCount > 0)
        {
            var openEdges = 0;
            foreach (var edge in geometry.Edges.Edges)
            {
                if (edge.Face1 < 0)
                    openEdges++;
            }

            if (openEdges == 0)
            {
                panel.AddLine("Surface", "closed", UiColors.StatusControlled);
            }
            else
            {
                panel.AddLine("Surface", $"{openEdges:N0} open edges", UiColors.StatusAttention);
            }
        }

        panel.SetAttributes(geometry.Attributes);
    }

    /** Rebuilt only when one of its numbers changes, so drawing stays allocation-free. */
    private static void UpdateSummary(View view)
    {
        var selectedCount = view.TableView.SelectedCount;
        var headline = view.Panel.Headline;
        if (ReferenceEquals(view.SummaryHeadline, headline) && selectedCount == view.SummarySelectedCount && view.Domain == view.SummaryDomain)
            return;

        view.SummaryHeadline = headline;
        view.SummarySelectedCount = selectedCount;
        view.SummaryDomain = view.Domain;
        view.Summary = selectedCount == 0
                           ? headline
                           : $"{headline}, {selectedCount:N0} {DomainLabels[(int)view.Domain]} selected";
    }

    private const float PickRadius = 8;
    private const int MaxVerticesForHover = 400_000;

    private const int PointsSegment = 0;
    private const int VerticesSegment = 1;
    private const int EdgesSegment = 2;
    private const int PrimitivesSegment = 3;
    private const int PartsSegment = 4;

    private static readonly PreviewSidebar.Segment[] Segments =
        [
            new(Icon.DomainPoints, "Points",
                "Positions in space. Primitives can share a point, so moving it moves all of them.", WorksWhileClosed: true),
            new(Icon.DomainVertices, "Vertices",
                "The corners of primitives. Each vertex uses one point. Where faces meet, they share the point, but each has its own vertex with its own normal and UVs.", WorksWhileClosed: true),
            new(Icon.DomainEdges, "Edges",
                "The lines between the corners of polygons. An edge with only one polygon is open; its second primitive is listed as -1.", WorksWhileClosed: true),
            new(Icon.DomainPrimitives, "Primitives",
                "Polygons and curves. Each connects a series of vertices.", WorksWhileClosed: true),
            new(Icon.DomainParts, "Parts",
                "Groups of primitives with their own pivot, such as the letters of a text or the pieces of a fractured object.", WorksWhileClosed: true),
            new(Icon.Info, "Stats",
                "Element counts, size, bounds, attributes, and whether the surface is closed."),
        ];

    /** In the order of <see cref="Segments"/>. */
    private static readonly AttributeDomain?[] SegmentDomains =
        [
            AttributeDomain.Point, AttributeDomain.Vertex, AttributeDomain.Edge, AttributeDomain.Primitive, AttributeDomain.Part, null,
        ];

    private static readonly Guid PreviewSymbolId = Guid.Parse("70c1d6d4-1e97-4c9d-93c8-93702000ab5b");
    private static readonly Guid PreviewInputId = Guid.Parse("76e0cf44-0f1a-451f-a0ce-bd5a9c2fb5ff");
    private static readonly string[] DomainLabels = ["points", "vertices", "primitives", "edges", "parts"];

    /** Shared by all geometry outputs and views, so switching ops keeps the layout. */
    private static readonly PreviewSidebar.State _sidebarState = new() { Selected = PrimitivesSegment };

    /** Shared by the views: each renders it and draws the result before the next view renders. */
    private readonly CommandPreview<Geometry> _preview = new(PreviewSymbolId, PreviewInputId, "_OutputPreviewGeometry");

    private readonly Dictionary<string, View> _views = new();
    private View? _lastView;
}
