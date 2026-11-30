using System.Numerics;

namespace T3.SystemUi;

/// <summary>
/// 
/// </summary>
public static class MouseInput
{
    /// <summary>
    /// This needs to be called from Imgui or Program 
    /// </summary>
    public static void Set(Vector2 newPosition, bool isLeftButtonDown)
    {
        LastPosition = newPosition;
        IsLeftButtonDown = isLeftButtonDown;
    }
        
    /// <summary>
    /// Called by the editor and Player with the number of the output view under the pointer, or -1 if none.
    /// </summary>
    public static void SetHoveredOutputIndex(int outputIndex)
    {
        HoveredOutputIndex = outputIndex;
    }

    public static Vector2 LastPosition { get; private set; } = Vector2.Zero;
    public static bool IsLeftButtonDown { get; private set; }

    /// <summary>The number of the output view under the pointer (0 for the Player window), or -1 if none.</summary>
    public static int HoveredOutputIndex { get; private set; } = -1;
    public static Guid SelectedChildId = Guid.Empty;
}