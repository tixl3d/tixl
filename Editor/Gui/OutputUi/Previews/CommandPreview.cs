#nullable enable
using ImGuiNET;
using T3.Core.DataTypes;
using T3.Core.Operator;
using T3.Core.Operator.Slots;
using T3.Core.Resource;
using T3.Editor.Gui.UiHelpers;

namespace T3.Editor.Gui.OutputUi.Previews;

/// <summary>
/// Renders a value through a parentless op that takes it as its input and draws it to a <see cref="Command"/>
/// output, as if the value were connected to that op with default parameters. The value is connected only while it
/// renders, so the preview never keeps the shown op alive.
/// </summary>
internal sealed class CommandPreview<T>
{
    public CommandPreview(Guid symbolId, Guid inputId, string symbolName)
    {
        _symbolId = symbolId;
        _inputId = inputId;
        _symbolName = symbolName;
        _onInstanceDisposed = OnInstanceDisposed;
    }

    /// <returns>False if the preview op can't be instantiated, e.g. while its package is reloading.</returns>
    public bool Render(Slot<T> valueSlot, EvaluationContext context)
    {
        if (!TryGetInstance())
            return false;

        // Reconnecting marks the input as changed, which would hide the transform gizmos upstream of it: they are only shown
        // for inputs whose value is in use. Versions are unique across slots, so the last one only matches for the same value.
        // It has to stay with the input, because all views of a type share the preview op's only parentless instance.
        var renderedVersion = _input!.DirtyFlag.ValueVersion;
        _input.AddConnection(valueSlot);
        _input.DirtyFlag.ValueVersion = renderedVersion;
        try
        {
            _commandRenderer.RenderForeignOutput(_output!, context);
        }
        finally
        {
            renderedVersion = _input.DirtyFlag.ValueVersion;
            _input.RemoveConnection();
            _input.DirtyFlag.ValueVersion = renderedVersion;
        }

        return true;
    }

    /// <summary>Draws the last render and leaves the cursor where it was, so controls can be drawn on top.</summary>
    public void DrawRendered(string viewId)
    {
        if (_output == null)
            return;

        var cursorPos = ImGui.GetCursorScreenPos();
        _commandRenderer.DrawRenderedOutput(_output, viewId);
        ImGui.SetCursorScreenPos(cursorPos);
    }

    /// <summary>Draws the last render stretched into <paramref name="screenRect"/>, outside the output canvas's pan and zoom.</summary>
    public void DrawRenderedInRect(ImRect screenRect)
    {
        var texture = _commandRenderer.RenderedTexture;
        if (texture == null || texture.IsDisposed)
            return;

        var srv = SrvManager.GetSrvForTexture(texture);
        if (srv != null)
            ImGui.GetWindowDrawList().AddImage((IntPtr)srv.ImGuiTextureId, screenRect.Min, screenRect.Max);
    }

    private bool TryGetInstance()
    {
        if (_instance != null)
            return _input != null && _output != null;

        if (!SymbolRegistry.TryGetSymbol(_symbolId, out var symbol)
            || !symbol.TryGetParentlessInstance(out var instance))
        {
            if (!_hasWarnedAboutMissingSymbol)
                Log.Warning($"Can't render the preview: [{_symbolName}] could not be instantiated.");

            _hasWarnedAboutMissingSymbol = true;
            return false;
        }

        instance.Disposing += _onInstanceDisposed;
        _instance = instance;

        foreach (var input in instance.Inputs)
        {
            if (input.Id == _inputId)
                _input = input as InputSlot<T>;
        }

        foreach (var output in instance.Outputs)
        {
            if (output is Slot<Command> commandOutput)
            {
                _output = commandOutput;
                break;
            }
        }

        return _input != null && _output != null;
    }

    private void OnInstanceDisposed(IResourceConsumer _)
    {
        if (_instance != null)
            _instance.Disposing -= _onInstanceDisposed;

        _instance = null;
        _input = null;
        _output = null;
    }

    private readonly Guid _symbolId;
    private readonly Guid _inputId;
    private readonly string _symbolName;
    private readonly CommandOutputUi _commandRenderer = new();
    private readonly Action<IResourceConsumer> _onInstanceDisposed;
    private Instance? _instance;
    private InputSlot<T>? _input;
    private Slot<Command>? _output;
    private bool _hasWarnedAboutMissingSymbol;
}
