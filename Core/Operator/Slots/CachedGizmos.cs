#nullable enable
using System;
using T3.Core.Operator.Interfaces;

namespace T3.Core.Operator.Slots;

/// <summary>
/// Shows the transform gizmos of selected operators whose output is cached. A gizmo is drawn by
/// <see cref="ITransformable.TransformCallback"/> while its operator updates, which doesn't happen if nothing changed.
/// Instead of recomputing the operator and everything after it, the invalidation walk marks all slots downstream of it
/// (<see cref="DirtyFlag.LeadsToGizmo"/>), and the first marked slot that is read from its cache reports the gizmos:
/// its reader provides the same camera and transform that the operator would have been evaluated with.
/// </summary>
/// <remarks>
/// This doesn't hold across a <see cref="Command"/>, because operators like [RenderTarget] or [Camera] change the
/// context for it. An output that turns a marked command into another type is therefore updated once per view.
/// </remarks>
public static class CachedGizmos
{
    /// <summary>
    /// Starts showing gizmos for the evaluation of one view. The callback can be called repeatedly for an operator.
    /// </summary>
    public static void BeginView(Action<Instance, EvaluationContext> showGizmo)
    {
        ShowGizmo = showGizmo;
        ViewIndex++;
    }

    public static void EndView()
    {
        ShowGizmo = null;
    }

    internal static bool IsActive => ShowGizmo != null;
    internal static Action<Instance, EvaluationContext>? ShowGizmo;
    internal static int ViewIndex;
}
