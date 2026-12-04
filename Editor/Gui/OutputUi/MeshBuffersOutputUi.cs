#nullable enable
using System.Diagnostics;
using ImGuiNET;
using T3.Core.DataTypes;
using T3.Core.DataTypes.Vector;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Core.Rendering;
using T3.Editor.Gui.OutputUi.Buffers;
using T3.Editor.Gui.OutputUi.Previews;
using T3.Editor.Gui.Styling;

namespace T3.Editor.Gui.OutputUi;

/// <summary>
/// Shows <see cref="MeshBuffers"/>: renders them like [VisualizeMesh] and, in a sidebar (see <see cref="PreviewSidebar"/>),
/// lists a readback of the vertices (<see cref="PbrVertex"/>) or the triangles' vertex indices, or the counts. Hovering a
/// vertex row marks it on the render. Views too small for the controls, like connection tooltips, only show the summary.
/// </summary>
/// <remarks>The tables, readbacks and measured layout are kept per view; the sidebar's segment is shared by all.</remarks>
internal sealed class MeshBuffersOutputUi : OutputUi<MeshBuffers>
{
    /** What one view of the output shows and has measured. */
    private sealed class View
    {
        public View()
        {
            VertexTable.ElementType = typeof(PbrVertex);
            TriangleTable.ElementType = typeof(Int3);
            TriangleTable.ShowsIntegers = true;
        }

        public readonly PreviewSidebar Sidebar = new(_sidebarState);
        public readonly PreviewPointGeometry HoveredPoint = new();
        public readonly BufferTableView VertexTable = new();
        public readonly BufferTableView TriangleTable = new();
        public readonly string?[] Counts = new string?[Segments.Length];
        public bool IsPresentingMesh;

        public string Summary = string.Empty;
        public int SummaryVertexCount = -1;
        public int SummaryTriangleCount = -1;
    }

    /** What the view drawn last presents, which is what the caller asks about right after drawing. */
    public override Type PresentedType => _lastView is { IsPresentingMesh: true } ? typeof(Command) : Type;

    public override IOutputUi Clone()
    {
        return new MeshBuffersOutputUi
                   {
                       OutputDefinition = OutputDefinition,
                       PosOnCanvas = PosOnCanvas,
                       Size = Size
                   };
    }

    protected override void Recompute(ISlot slot, EvaluationContext context, string viewId)
    {
        var view = GetView(viewId);
        view.IsPresentingMesh = false;
        if (slot is not Slot<MeshBuffers> meshSlot || PreviewLayout.IsCompactView())
        {
            EvaluateWithoutGizmos(slot, context);
            return;
        }

        // The mesh is pulled through the visualizer, so it needn't be evaluated on its own first.
        var sidebar = view.Sidebar;
        if (sidebar.ShowsPreview)
        {
            sidebar.BeginView(context);
            var previousOverlay = context.PreviewOverlay;
            var overlay = previousOverlay;
            var hasHovered = view.VertexTable.TryGetHoveredPosition(out var hovered) && sidebar.Selected == VerticesSegment;
            overlay.Hovered = view.HoveredPoint.Get(hasHovered, hovered);
            context.PreviewOverlay = overlay;
            view.IsPresentingMesh = _preview.Render(meshSlot, context);
            context.PreviewOverlay = previousOverlay;
            sidebar.EndView(context);
        }

        if (!view.IsPresentingMesh)
            EvaluateWithoutGizmos(slot, context);

        var mesh = meshSlot.Value;
        if (mesh == null)
            return;

        if (sidebar.Selected == VerticesSegment && IsDefined(mesh.VertexBuffer))
            view.VertexTable.UpdateReadback(mesh.VertexBuffer);
        else if (sidebar.Selected == TrianglesSegment && IsDefined(mesh.IndicesBuffer))
            view.TriangleTable.UpdateReadback(mesh.IndicesBuffer);
    }

    protected override void DrawTypedValue(ISlot slot, string viewId)
    {
        if (slot is not Slot<MeshBuffers> meshSlot)
        {
            Debug.Assert(false);
            return;
        }

        var view = GetView(viewId);
        var mesh = meshSlot.Value;
        var isDefined = mesh != null && IsDefined(mesh.VertexBuffer) && IsDefined(mesh.IndicesBuffer);
        if (isDefined)
            UpdateSummary(view, mesh!);

        if (PreviewLayout.IsCompactView() || !isDefined)
        {
            view.IsPresentingMesh = false;
            CustomComponents.StylizedText(nameof(MeshBuffers), Fonts.FontSmall, UiColors.TextMuted);
            ImGui.TextUnformatted(isDefined ? view.Summary : "Undefined");
            return;
        }

        if (view.IsPresentingMesh)
        {
            DrawRendered(view, viewId);
        }

        var sidebar = view.Sidebar;
        if (!sidebar.Begin(Segments, view.Counts))
        {
            view.VertexTable.ClearHover();
            PreviewLayout.DrawSummary(view.Summary);
            return;
        }

        switch (sidebar.Selected)
        {
            case VerticesSegment:
                view.VertexTable.DrawRangeControls(mesh!.VertexBuffer.ElementCount);
                view.VertexTable.DrawTable();
                break;
            case TrianglesSegment:
                view.VertexTable.ClearHover();
                view.TriangleTable.DrawRangeControls(mesh!.IndicesBuffer.ElementCount);
                view.TriangleTable.DrawTable();
                break;
            default:
                view.VertexTable.ClearHover();
                ImGui.TextUnformatted(view.Summary);
                break;
        }

        sidebar.End();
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

    private static bool IsDefined(BufferWithViews? buffer)
    {
        return buffer?.Buffer is { IsDisposed: false } && buffer.ElementStride > 0;
    }

    /** Rebuilt only when the counts change, so drawing stays allocation-free. */
    private static void UpdateSummary(View view, MeshBuffers mesh)
    {
        var vertexCount = mesh.VertexBuffer.ElementCount;
        var triangleCount = mesh.IndicesBuffer.ElementCount;
        if (vertexCount == view.SummaryVertexCount && triangleCount == view.SummaryTriangleCount)
            return;

        view.SummaryVertexCount = vertexCount;
        view.SummaryTriangleCount = triangleCount;
        view.Summary = $"{vertexCount:N0} vertices, {triangleCount:N0} triangles";
        view.Counts[VerticesSegment] = PreviewSidebar.FormatCount(vertexCount);
        view.Counts[TrianglesSegment] = PreviewSidebar.FormatCount(triangleCount);
    }

    private const int VerticesSegment = 1;
    private const int TrianglesSegment = 2;

    private static readonly PreviewSidebar.Segment[] Segments =
        [
            new(Icon.Hidden, "Hide the sidebar; the mesh uses the whole view."),
            new(Icon.DomainVertices, "Vertices: read the vertex buffer back from the GPU, one row per vertex with position, normal, tangents, UVs and color."),
            new(Icon.DomainPrimitives, "Triangles: the three vertex indices of each triangle."),
            new(Icon.Info, "Vertex and triangle counts."),
        ];

    private static readonly Guid PreviewSymbolId = Guid.Parse("ca23d69c-9dbf-421a-9c75-205c3eab3101");
    private static readonly Guid PreviewInputId = Guid.Parse("f13f5753-d17d-4234-a605-a99fab1a57b5");

    /** Shared by all mesh outputs and views, so switching ops keeps the layout. */
    private static readonly PreviewSidebar.State _sidebarState = new();

    /** Shared by the views: each renders it and draws the result before the next view renders. */
    private readonly CommandPreview<MeshBuffers> _preview = new(PreviewSymbolId, PreviewInputId, "_OutputPreviewMesh");

    private readonly Dictionary<string, View> _views = new();
    private View? _lastView;
}
