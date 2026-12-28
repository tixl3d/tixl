#nullable enable
using T3.Editor.Gui.UiHelpers;

namespace T3.Editor.Gui.Interaction.Camera;

/// <summary>Labels and explanations of the mouse schemes, shared by the settings and the camera menu.</summary>
internal static class CameraMouseSchemeTexts
{
    public static string GetLabel(UserSettings.CameraMouseSchemes scheme)
    {
        return scheme == UserSettings.CameraMouseSchemes.Select ? SelectLabel : OrbitLabel;
    }

    public static string GetDescription(UserSettings.CameraMouseSchemes scheme)
    {
        return scheme == UserSettings.CameraMouseSchemes.Select ? SelectDescription : OrbitDescription;
    }

    private const string OrbitLabel = "Left Mouse Orbits";
    private const string SelectLabel = "Left Mouse Selects";

    private const string OrbitDescription = "Left drag orbits, right drag pans, middle drag looks around and the wheel zooms. WASD moves the camera.";

    private const string SelectDescription = """
                                             Keeps the left button free for gizmos and for operators that use the mouse.
                                             Right drag orbits, middle drag pans, and Alt+right drag or the wheel zooms. Ctrl+right drag looks around.
                                             Hold the right button to fly with WASD; the wheel then sets the speed.
                                             """;

    public const string AllDescriptions = OrbitLabel + ": " + OrbitDescription + "\n\n" + SelectLabel + ": " + SelectDescription;
}
