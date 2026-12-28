#nullable enable
using Newtonsoft.Json;
using T3.Core.Operator.Interfaces;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.UiModel.ProjectHandling;

namespace T3.Editor.Gui.Interaction.Camera;

/// <summary>
/// A camera view to return to with a digit key. Stored per project next to the operator bookmarks of the graph.
/// The first digits look from the front, side and top until something else is stored on them.
/// </summary>
public sealed class ViewBookmark
{
    public Vector3 Position;
    public Vector3 Target;

    /** Degrees. */
    public float Roll;

    /** Vertical, in radians. */
    public float FieldOfView;

    public bool IsOrthographic;

    [JsonIgnore]
    internal string Label => _label ??= GetName() + (IsOrthographic ? " (Orthographic)" : " (Perspective)");

    internal static ViewBookmark From(ICamera camera, bool isOrthographic)
    {
        return new ViewBookmark
                   {
                       Position = camera.CameraPosition,
                       Target = camera.CameraTarget,
                       Roll = camera.CameraRoll,
                       FieldOfView = camera is ViewCamera viewCamera ? viewCamera.FieldOfView : camera.CameraDefinition.FieldOfView,
                       IsOrthographic = isOrthographic,
                   };
    }

    internal bool IsSameView(ViewBookmark other)
    {
        var tolerance = 0.001f * Vector3.Distance(Position, Target);
        return Vector3.Distance(Position, other.Position) <= tolerance
               && Vector3.Distance(Target, other.Target) <= tolerance
               && MathF.Abs(Roll - other.Roll) < 0.01f
               && IsOrthographic == other.IsOrthographic;
    }

    /// <summary>Null if nothing is stored on the digit.</summary>
    internal static ViewBookmark? Get(int index)
    {
        var projectId = ProjectView.Focused?.RootInstance?.Symbol.Id;
        return projectId != null
               && UserSettings.Config.ViewBookmarks.TryGetValue(projectId.Value, out var bookmarks)
               && index < bookmarks.Length
                   ? bookmarks[index]
                   : null;
    }

    internal static void Set(int index, ViewBookmark? bookmark)
    {
        var projectId = ProjectView.Focused?.RootInstance?.Symbol.Id;
        if (projectId == null)
            return;

        if (!UserSettings.Config.ViewBookmarks.TryGetValue(projectId.Value, out var bookmarks) || bookmarks.Length != SlotCount)
        {
            var resized = new ViewBookmark?[SlotCount];
            bookmarks?.AsSpan(0, Math.Min(bookmarks.Length, SlotCount)).CopyTo(resized);
            bookmarks = resized;
            UserSettings.Config.ViewBookmarks[projectId.Value] = bookmarks;
        }

        bookmarks[index] = bookmark;
        UserSettings.Save();
    }

    /// <summary>Digits that look from a side while nothing is stored on them. They keep target, distance and projection.</summary>
    internal static bool TryGetDefault(int index, out Vector3 side, out string label)
    {
        (side, label) = index switch
                            {
                                1 => (Vector3.UnitZ, "Front"),
                                2 => (Vector3.UnitX, "Side"),
                                3 => (Vector3.UnitY, "Top"),
                                _ => (Vector3.Zero, string.Empty),
                            };
        return side != Vector3.Zero;
    }

    internal static string GetDigit(int index) => _digits[index];

    /// <summary>The side of the target the direction points to, if it is along an axis.</summary>
    internal static bool TryGetSide(Vector3 fromTarget, out Vector3 side, out string name)
    {
        side = Vector3.Zero;
        name = string.Empty;
        var length = fromTarget.Length();
        if (length <= 0)
            return false;

        foreach (var (candidate, candidateName) in _sides)
        {
            if (Vector3.Dot(fromTarget, candidate) < MinAlignment * length)
                continue;

            side = candidate;
            name = candidateName;
            return true;
        }

        return false;
    }

    private string GetName() => TryGetSide(Position - Target, out _, out var name) ? name : "Custom";

    internal const int SlotCount = 10;

    /** Within a degree, because views stop just short of straight up and down. */
    private const float MinAlignment = 0.9999f;

    private static readonly (Vector3 Side, string Name)[] _sides =
        [
            (Vector3.UnitZ, "Front"),
            (-Vector3.UnitZ, "Back"),
            (Vector3.UnitX, "Side"),
            (-Vector3.UnitX, "Left Side"),
            (Vector3.UnitY, "Top"),
            (-Vector3.UnitY, "Bottom"),
        ];

    private static readonly string[] _digits = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];

    private string? _label;
}
