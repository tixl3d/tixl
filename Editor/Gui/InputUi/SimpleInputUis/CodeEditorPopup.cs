#nullable enable
using System.Diagnostics.CodeAnalysis;
using ImGuiNET;
using T3.Core.Operator;
using T3.Core.DataTypes.Vector;
using T3.Core.Operator.Interfaces;
using T3.Core.Operator.Slots;
using T3.Core.Resource.ShaderCompiling;
using T3.Core.Utils;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.Gui.Windows;
using T3.Editor.UiModel.InputsAndTypes;
using T3.Editor.UiModel.ProjectHandling;

namespace T3.Editor.Gui.InputUi.SimpleInputUis;

/// <summary>
/// A resizable popup for editing a <see cref="StringInputUi.UsageType.Code"/> input at a comfortable size: line numbers,
/// marked problem lines and a list of every problem the compiler reported. For ops that splice the code into a shader
/// template it can also show the source that was actually compiled, read-only and with its own line numbers, because
/// a problem outside the snippet can only be found there.
/// </summary>
/// <remarks>
/// Pinning turns the popup into a floating window that stays open when clicking elsewhere and keeps editing its
/// operator when the selection changes, so the graph and the output can be used next to it.
/// </remarks>
[HelpUiID("CodeEditorPopup")]
internal sealed class CodeEditorPopup
{
    /** Edits a pinned operator's input. Stores the instance path, so it survives reloads and selection changes. */
    private sealed class PinnedEditor(CodeEditorPopup editor, IReadOnlyList<Guid> instancePath, ProjectView? projectView, Guid inputId,
                                      string inputName, string language, string operatorName, Vector2 position, string windowId)
    {
        public readonly CodeEditorPopup Editor = editor;
        public readonly IReadOnlyList<Guid> InstancePath = instancePath;
        public readonly Guid InputId = inputId;
        public readonly string InputName = inputName;
        public readonly string Language = language;
        public readonly string OperatorName = operatorName;
        public readonly string WindowId = windowId;

        /** Where the window was last drawn, so a newly pinned editor can avoid covering it. */
        public Vector2 Position = position;

        public bool IsPlacementPending = true;
        public bool IsFocusRequested;

        /** Falls back to the focused project, so the pin survives closing and reopening the project. */
        public bool TryResolveInput([NotNullWhen(true)] out Instance? instance, [NotNullWhen(true)] out InputSlot<string>? inputSlot)
        {
            instance = null;
            if (_projectView is { GraphView.Destroyed: false })
                instance = _projectView.Structure.GetInstanceFromIdPath(InstancePath);

            if (instance == null && ProjectView.Focused is { } focused)
            {
                instance = focused.Structure.GetInstanceFromIdPath(InstancePath);
                if (instance != null)
                    _projectView = focused;
            }

            inputSlot = null;
            if (instance == null)
                return false;

            foreach (var slot in instance.Inputs)
            {
                if (slot.Id != InputId)
                    continue;

                inputSlot = slot as InputSlot<string>;
                break;
            }

            return inputSlot != null;
        }

        private ProjectView? _projectView = projectView;
    }

    private readonly record struct ReopenRequest(CodeEditorPopup Editor, Vector2 Position);

    /// <param name="TargetLine">The line to jump to, counted in the code or in the compiled source; 0 when it can't be shown.</param>
    private readonly record struct Problem(bool IsError, string Label, string Text, int TargetLine, bool IsInCompiledSource, string? Note);

    /// <summary>Must be called in the same ImGui ID scope as <see cref="Draw"/>.</summary>
    public static void Open(Instance instance, Guid inputId, Vector2 position)
    {
        foreach (var pinned in _pinnedEditors)
        {
            if (pinned.InputId != inputId || !instance.InstancePath.SequenceEqual(pinned.InstancePath))
                continue;

            pinned.IsFocusRequested = true;
            return;
        }

        ImGui.OpenPopup(PopupId);
        ImGui.SetNextWindowPos(position);
        _popup.Reset(instance.SymbolChildId, inputId);
    }

    /// <param name="status">The problem shown below the inline field; listed when the compiler's own list isn't available.</param>
    public static InputEditStateFlags Draw(Instance instance, Guid inputId, string inputName, string language, ref string value,
                                           InputStatus? status)
    {
        if (_reopenRequest is { } request && request.Editor._instanceId == instance.SymbolChildId && request.Editor._inputId == inputId)
        {
            _reopenRequest = null;
            _popup = request.Editor;
            ImGui.OpenPopup(PopupId);
            ImGui.SetNextWindowPos(request.Position);
        }

        var editor = _popup;
        if (instance.SymbolChildId != editor._instanceId || inputId != editor._inputId)
            return InputEditStateFlags.Nothing;

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8, 8) * T3Ui.UiScaleFactor);
        // NoMove: a press in the corner resizes instead of moving; the header moves the popup explicitly.
        var isOpen = ImGui.BeginPopup(PopupId, ImGuiWindowFlags.NoMove);
        ImGui.PopStyleVar();
        if (!isOpen)
        {
            // Closing removes the field before it can report the end of an edit, which would leave it out of undo.
            if (!editor._hasUnfinishedEdit)
                return InputEditStateFlags.Nothing;

            editor._hasUnfinishedEdit = false;
            return InputEditStateFlags.Finished;
        }

        var editResult = editor.DrawContent(instance, inputId, inputName, language, null, ref value, status, isReadOnly: false,
                                            out var isPinToggled);
        var shouldClose = ImGui.IsKeyPressed(ImGuiKey.Escape, false);
        if (isPinToggled)
        {
            _pinnedEditors.Add(new PinnedEditor(editor, instance.InstancePath, ProjectView.Focused, inputId, inputName, language,
                                                instance.SymbolChild?.ReadableName ?? instance.Symbol.Name,
                                                FindFreePinPosition(ImGui.GetWindowPos()), $"##pinnedCodeEditor{_pinnedWindowCount++}"));
            _popup = new CodeEditorPopup { _size = editor._size };
            shouldClose = true;
        }

        if (shouldClose)
        {
            ImGui.CloseCurrentPopup();
            if (editor._hasUnfinishedEdit)
            {
                editor._hasUnfinishedEdit = false;
                editResult |= InputEditStateFlags.Finished;
            }
        }

        ImGui.EndPopup();
        return editResult;
    }

    /// <summary>
    /// Draws the pinned editors as floating windows. Call once per frame after the windows, so an unpinned editor can
    /// return to its popup when the parameter window draws that operator in the next frame.
    /// </summary>
    public static void DrawPinned()
    {
        _reopenRequest = null;
        for (var index = _pinnedEditors.Count - 1; index >= 0; index--)
        {
            if (!DrawPinnedEditor(_pinnedEditors[index]))
                _pinnedEditors.RemoveAt(index);
        }
    }

    /// <returns>False when the editor was unpinned.</returns>
    private static bool DrawPinnedEditor(PinnedEditor pinned)
    {
        // An operator that can't be found, e.g. after deleting it, keeps its pin and returns with an undo.
        if (!pinned.TryResolveInput(out var instance, out var inputSlot))
            return true;

        var editor = pinned.Editor;
        var input = inputSlot.Input;
        if (input.IsDefault)
            input.Value.Assign(input.DefaultValue);

        if (pinned.IsPlacementPending)
        {
            ImGui.SetNextWindowPos(pinned.Position);
            pinned.IsPlacementPending = false;
        }

        if (pinned.IsFocusRequested)
        {
            ImGui.SetNextWindowFocus();
            pinned.IsFocusRequested = false;
        }

        var style = ImGui.GetStyle();
        ImGui.PushStyleColor(ImGuiCol.WindowBg, style.Colors[(int)ImGuiCol.PopupBg]);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(8, 8) * T3Ui.UiScaleFactor);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, style.PopupRounding);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, style.PopupBorderSize);
        var isVisible = ImGui.Begin(pinned.WindowId, PinnedWindowFlags);
        ImGui.PopStyleVar(3);
        ImGui.PopStyleColor();

        var isStillPinned = true;
        if (isVisible)
        {
            pinned.Position = ImGui.GetWindowPos();
            var hasStatus = CodeInputStatus.TryGet(instance, pinned.InputId, out var status);
            ref var value = ref inputSlot.TypedInputValue.Value;
            value ??= string.Empty;

            var editState = editor.DrawContent(instance, pinned.InputId, pinned.InputName, pinned.Language, pinned.OperatorName,
                                               ref value, hasStatus ? status : null, inputSlot.HasInputConnections, out var isPinToggled);

            if (ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && ImGui.IsKeyPressed(ImGuiKey.Escape, false))
            {
                // Leaves the field like a click elsewhere would; its edit then finishes in the next frame.
                ImGui.SetWindowFocus(null!);
            }

            if (isPinToggled)
            {
                if (editor._hasUnfinishedEdit)
                {
                    editor._hasUnfinishedEdit = false;
                    editState |= InputEditStateFlags.Finished;
                }

                _reopenRequest = new ReopenRequest(editor, ImGui.GetWindowPos());
                isStillPinned = false;
            }

            if (editState != InputEditStateFlags.Nothing)
                ParameterWindow.HandleInputEditState(instance, inputSlot, editState);
        }

        ImGui.End();
        return isStillPinned;
    }

    /** Steps down and right past pinned editors at the same place, since popups of different operators open at the same row. */
    private static Vector2 FindFreePinPosition(Vector2 position)
    {
        var step = MathF.Round(ImGui.GetFrameHeight());
        var isTaken = true;
        while (isTaken)
        {
            isTaken = false;
            foreach (var pinned in _pinnedEditors)
            {
                if (Vector2.DistanceSquared(pinned.Position, position) >= step * step / 4)
                    continue;

                position += new Vector2(step);
                isTaken = true;
                break;
            }
        }

        return position;
    }

    private void Reset(Guid instanceId, Guid inputId)
    {
        _instanceId = instanceId;
        _inputId = inputId;
        _showCompiledSource = false;
        _pendingCursorLine = 0;
        _scrollToLine = 0;
        _hasUnfinishedEdit = false;
    }

    /// <param name="operatorName">Shown in the header while pinned, because the editor no longer follows the selection.</param>
    private InputEditStateFlags DrawContent(Instance instance, Guid inputId, string inputName, string language, string? operatorName,
                                            ref string value, InputStatus? status, bool isReadOnly, out bool isPinToggled)
    {
        var hasCompiledSource = CodeInputStatus.TryGetCompiledSource(instance, inputId, out var compiledSource, out var firstLine,
                                                                     out var diagnostics);
        if (!hasCompiledSource)
            _showCompiledSource = false;

        var snippetLineCount = CountLines(value);
        UpdateProblems(diagnostics, status, firstLine, snippetLineCount);

        var scale = T3Ui.UiScaleFactor;
        var width = MathF.Round(_size.X * scale);
        isPinToggled = DrawHeader(width, inputName, language, operatorName, hasCompiledSource);
        FormInputs.AddVerticalSpace(4);

        // A pinned editor only claims the key while its field is active, so Esc keeps working elsewhere.
        if (operatorName == null || (ImGui.IsAnyItemActive() && ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows)))
            DrawUtils.ClaimEscapeFromTextInputs();

        var editResult = DrawCode(width, MathF.Round(_size.Y * scale), ref value, compiledSource, firstLine, snippetLineCount, isReadOnly);
        FormInputs.AddVerticalSpace(4);
        DrawProblems(width);

        CustomComponents.DrawPopupResizeGrip(ref _size, MinSize, ref _isResizing);
        return editResult;
    }

    /// <returns>True when the pin was clicked.</returns>
    private bool DrawHeader(float width, string inputName, string language, string? operatorName, bool hasCompiledSource)
    {
        var rowStart = ImGui.GetCursorScreenPos();
        var iconSize = new Vector2(ImGui.GetFrameHeight());
        CustomComponents.DrawPopupMoveGrip("##moveCodePopup", iconSize);

        ImGui.SameLine(0, MathF.Round(2 * T3Ui.UiScaleFactor));
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(inputName);
        if (language.Length > 0)
        {
            ImGui.SameLine();
            ImGui.PushStyleColor(ImGuiCol.Text, UiColors.TextMuted.Rgba);
            ImGui.TextUnformatted(language);
            ImGui.PopStyleColor();
        }

        if (operatorName != null)
        {
            ImGui.SameLine();
            ImGui.PushStyleColor(ImGuiCol.Text, UiColors.TextMuted.Rgba);
            ImGui.TextUnformatted(operatorName);
            ImGui.PopStyleColor();
        }

        var isPinned = operatorName != null;
        var pinLeft = rowStart.X + width - iconSize.X;
        ImGui.SameLine();
        ImGui.SetCursorScreenPos(new Vector2(pinLeft, rowStart.Y));
        var isPinToggled = CustomComponents.IconButton(Icon.Pin, iconSize,
                                                       isPinned ? CustomComponents.ButtonStates.Activated : CustomComponents.ButtonStates.Default);
        CustomComponents.TooltipForLastItem(isPinned ? "Unpin" : "Pin",
                                            isPinned
                                                ? "Closes the editor, or turns it back into a popup if its operator is shown in the parameters."
                                                : "Keeps the editor open when clicking elsewhere and when selecting other operators.");

        if (hasCompiledSource)
            DrawCompiledSourceToggle(rowStart, pinLeft - rowStart.X - MathF.Round(4 * T3Ui.UiScaleFactor), iconSize.Y);

        CustomComponents.HandlePopupHeaderDrag(rowStart.Y + iconSize.Y, ref _isMoving);
        return isPinToggled;
    }

    private void DrawCompiledSourceToggle(Vector2 rowStart, float width, float height)
    {
        const string label = "Compiled source";
        var buttonWidth = MathF.Round(ImGui.CalcTextSize(label).X + ImGui.GetStyle().FramePadding.X * 2);
        ImGui.SameLine();
        ImGui.SetCursorScreenPos(new Vector2(MathF.Round(rowStart.X + width - buttonWidth), rowStart.Y));
        if (CustomComponents.ToggleButton(ref _showCompiledSource, label, new Vector2(buttonWidth, height)))
        {
            _pendingCursorLine = 0;
            _scrollToLine = 0;
        }

        CustomComponents.TooltipForLastItem("Compiled source",
                                            "The full shader this code was spliced into, read-only and with its own line numbers. "
                                            + "Problems outside your code, e.g. in the template, are only found here.");
    }

    private InputEditStateFlags DrawCode(float width, float height, ref string value, string compiledSource, int firstLine,
                                         int snippetLineCount, bool isReadOnly)
    {
        var editResult = InputEditStateFlags.Nothing;
        var showsCompiled = _showCompiledSource;

        ImGui.PushFont(Fonts.Code);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, UiColors.BackgroundInputField.Rgba);
        ImGui.BeginChild("##codeBody", new Vector2(width, height));

        var lineHeight = ImGui.GetTextLineHeight();
        var framePadding = ImGui.GetStyle().FramePadding;
        var lineCount = showsCompiled ? CountLines(compiledSource) : snippetLineCount;
        var digitCount = lineCount < 10 ? 1 : (int)MathF.Floor(MathF.Log10(lineCount)) + 1;
        var gutterWidth = MathF.Round((digitCount + 1) * ImGui.CalcTextSize("0").X + framePadding.X);

        var origin = ImGui.GetCursorScreenPos();
        var visibleTop = ImGui.GetWindowPos().Y;
        var visibleBottom = visibleTop + ImGui.GetWindowHeight();
        var textTop = origin.Y + framePadding.Y;

        if (_scrollToLine > 0)
        {
            var targetTop = framePadding.Y + (_scrollToLine - 1) * lineHeight;
            ImGui.SetScrollY(MathF.Max(0, targetTop - height / 3));
            _scrollToLine = 0;
        }

        // Only the visible rows get a number and a mark, so long compiled sources cost nothing extra.
        var drawList = ImGui.GetWindowDrawList();
        var firstVisible = Math.Max(0, (int)((visibleTop - textTop) / lineHeight));
        var lastVisible = Math.Min(lineCount - 1, (int)((visibleBottom - textTop) / lineHeight) + 1);
        var rowRight = origin.X + ImGui.GetContentRegionAvail().X;
        for (var index = firstVisible; index <= lastVisible; index++)
        {
            var lineNumber = index + 1;
            var rowTop = MathF.Round(textTop + index * lineHeight);
            var mark = FindMark(lineNumber, showsCompiled);
            var isInSnippet = showsCompiled && firstLine > 0 && lineNumber >= firstLine && lineNumber < firstLine + snippetLineCount;
            if (mark != null)
            {
                drawList.AddRectFilled(new Vector2(origin.X, rowTop), new Vector2(rowRight, rowTop + lineHeight), mark.Value.Fade(0.18f));
            }
            else if (isInSnippet)
            {
                drawList.AddRectFilled(new Vector2(origin.X, rowTop), new Vector2(rowRight, rowTop + lineHeight), UiColors.StatusAutomated.Fade(0.1f));
            }

            var label = GetNumberLabel(lineNumber);
            var labelWidth = ImGui.CalcTextSize(label).X;
            var numberColor = mark ?? (isInSnippet ? UiColors.TextMuted : UiColors.TextMuted.Fade(0.6f));
            drawList.AddText(new Vector2(origin.X + gutterWidth - framePadding.X - labelWidth, rowTop).Floor(), numberColor, label);
        }

        // Sized to the whole text, so it never scrolls itself and this child scrolls numbers and text together.
        var fieldHeight = MathF.Max(lineCount * lineHeight + framePadding.Y * 2 + lineHeight, ImGui.GetContentRegionAvail().Y);
        ImGui.SetCursorScreenPos(new Vector2(origin.X + gutterWidth, origin.Y));
        ImGui.PushStyleColor(ImGuiCol.FrameBg, Color.Transparent.Rgba);
        var fieldSize = new Vector2(ImGui.GetContentRegionAvail().X, fieldHeight);
        if (showsCompiled)
        {
            var readOnlySource = compiledSource;
            ImGui.InputTextMultiline("##compiledSource", ref readOnlySource, (uint)Math.Max(readOnlySource.Length + 1, 1), fieldSize,
                                     ImGuiInputTextFlags.ReadOnly);
        }
        else
        {
            // Clicking a problem took the focus, so the field is activated again; the callback then places the cursor.
            if (_pendingCursorLine > 0)
                ImGui.SetKeyboardFocusHere();

            var flags = isReadOnly ? ImGuiInputTextFlags.CallbackAlways | ImGuiInputTextFlags.ReadOnly : ImGuiInputTextFlags.CallbackAlways;
            _drawnEditor = this;
            var isChanged = ImGui.InputTextMultiline("##code", ref value, MaxCodeLength, fieldSize, flags, _textCallback);
            _drawnEditor = null;
            if (isChanged)
            {
                editResult |= InputEditStateFlags.Modified;
                _hasUnfinishedEdit = true;
            }

            if (ImGui.IsItemActivated())
                editResult |= InputEditStateFlags.Started;

            if (ImGui.IsItemDeactivatedAfterEdit())
            {
                editResult |= InputEditStateFlags.Finished;
                _hasUnfinishedEdit = false;
            }

            if (ImGui.IsItemActive() && _cursorLine != _followedCursorLine)
            {
                _followedCursorLine = _cursorLine;
                KeepLineVisible(textTop + _cursorLine * lineHeight, lineHeight, visibleTop, visibleBottom);
            }
        }

        ImGui.PopStyleColor();
        ImGui.EndChild();
        ImGui.PopStyleColor();
        ImGui.PopFont();
        return editResult;
    }

    private static void KeepLineVisible(float lineTop, float lineHeight, float visibleTop, float visibleBottom)
    {
        if (lineTop < visibleTop)
        {
            ImGui.SetScrollY(ImGui.GetScrollY() - (visibleTop - lineTop));
        }
        else if (lineTop + lineHeight > visibleBottom)
        {
            ImGui.SetScrollY(ImGui.GetScrollY() + (lineTop + lineHeight - visibleBottom));
        }
    }

    private void DrawProblems(float width)
    {
        ImGui.PushFont(Fonts.FontSmall);
        var rowHeight = ImGui.GetTextLineHeightWithSpacing();
        var visibleRows = Math.Clamp(_problems.Count, 1, MaxVisibleProblemRows);
        ImGui.BeginChild("##problems", new Vector2(width, MathF.Ceiling(visibleRows * rowHeight)));

        if (_problems.Count == 0)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, UiColors.TextMuted.Rgba);
            ImGui.TextUnformatted("No problems");
            ImGui.PopStyleColor();
        }

        var labelWidth = 0f;
        foreach (var problem in _problems)
            labelWidth = MathF.Max(labelWidth, ImGui.CalcTextSize(problem.Label).X);

        labelWidth = MathF.Round(labelWidth + 8 * T3Ui.UiScaleFactor);
        for (var index = 0; index < _problems.Count; index++)
        {
            var problem = _problems[index];
            ImGui.PushID(index);
            var rowStart = ImGui.GetCursorScreenPos();
            var canJump = problem.TargetLine > 0;
            if (ImGui.InvisibleButton("##problem", new Vector2(width, rowHeight)) && canJump)
                JumpTo(problem);

            var isHovered = ImGui.IsItemHovered();
            var drawList = ImGui.GetWindowDrawList();
            if (isHovered && canJump)
                drawList.AddRectFilled(rowStart, rowStart + new Vector2(width, rowHeight), UiColors.BackgroundHover);

            var color = problem.IsError ? UiColors.StatusError : UiColors.StatusWarning;
            drawList.AddText(rowStart, color, problem.Label);
            drawList.AddText(rowStart + new Vector2(labelWidth, 0), isHovered ? UiColors.ForegroundFull : UiColors.Text, problem.Text);
            if (isHovered)
                CustomComponents.TooltipForLastItem(problem.Text, problem.Note);

            ImGui.PopID();
        }

        ImGui.EndChild();
        ImGui.PopFont();
    }

    private void JumpTo(Problem problem)
    {
        _showCompiledSource = problem.IsInCompiledSource;
        _scrollToLine = problem.TargetLine;
        _pendingCursorLine = problem.IsInCompiledSource ? 0 : problem.TargetLine;
    }

    private Color? FindMark(int lineNumber, bool showsCompiled)
    {
        Color? mark = null;
        foreach (var problem in _problems)
        {
            if (problem.TargetLine != lineNumber || problem.IsInCompiledSource != showsCompiled)
                continue;

            if (problem.IsError)
                return UiColors.StatusError;

            mark = UiColors.StatusWarning;
        }

        return mark;
    }

    /// <summary>
    /// Rebuilt only when what it's made from changed, so the labels are not formatted every frame. A line in the
    /// compiled source maps to the code when it falls into it; otherwise it can only be shown in the compiled source.
    /// </summary>
    private void UpdateProblems(IReadOnlyList<ShaderCompileFailures.Diagnostic> diagnostics, InputStatus? status, int firstLine,
                                       int snippetLineCount)
    {
        var statusMessage = status?.Message;
        if (ReferenceEquals(diagnostics, _problemsDiagnostics) && ReferenceEquals(statusMessage, _problemsStatusMessage)
                                                               && firstLine == _problemsFirstLine && snippetLineCount == _problemsSnippetLineCount)
            return;

        _problemsDiagnostics = diagnostics;
        _problemsStatusMessage = statusMessage;
        _problemsFirstLine = firstLine;
        _problemsSnippetLineCount = snippetLineCount;
        _problems.Clear();

        foreach (var diagnostic in diagnostics)
        {
            if (diagnostic.File.Length > 0)
            {
                _problems.Add(new Problem(diagnostic.IsError, $"{diagnostic.File}:{diagnostic.Line}", diagnostic.Text, 0, false,
                                          "In an included file, which can't be edited here."));
                continue;
            }

            var snippetLine = firstLine > 0 ? diagnostic.Line - firstLine + 1 : 0;
            if (snippetLine >= 1 && snippetLine <= snippetLineCount)
            {
                _problems.Add(new Problem(diagnostic.IsError, $"Line {snippetLine}", diagnostic.Text, snippetLine, false, null));
            }
            else if (diagnostic.Line > 0)
            {
                _problems.Add(new Problem(diagnostic.IsError, $"Template line {diagnostic.Line}", diagnostic.Text, diagnostic.Line, true,
                                          "Outside your code. Click to show it in the compiled source."));
            }
            else
            {
                _problems.Add(new Problem(diagnostic.IsError, string.Empty, diagnostic.Text, 0, false, null));
            }
        }

        if (diagnostics.Count > 0 || status is not { Message.Length: > 0 } shown)
            return;

        // Ops that check their code themselves (e.g. C# snippets) report one problem, already counted within the code.
        var text = shown.Message;
        var lineEnd = text.IndexOf('\n');
        if (lineEnd >= 0)
            text = text[..lineEnd];

        if (shown.Line > 0 && text.StartsWith("Line ", StringComparison.OrdinalIgnoreCase) && text.IndexOf(':') is var colon and > 0)
            text = text[(colon + 1)..].Trim();

        _problems.Add(new Problem(shown.IsError, shown.Line > 0 ? $"Line {shown.Line}" : string.Empty, text, shown.Line, false, null));
    }

    private static unsafe int OnTextCallback(ImGuiInputTextCallbackData* rawData)
    {
        var editor = _drawnEditor;
        if (editor == null)
            return 0;

        var data = new ImGuiInputTextCallbackDataPtr(rawData);
        var buffer = (byte*)data.Buf;
        if (editor._pendingCursorLine > 0)
        {
            var offset = 0;
            for (var line = 1; offset < data.BufTextLen && line < editor._pendingCursorLine; offset++)
            {
                if (buffer[offset] == '\n')
                    line++;
            }

            data.CursorPos = offset;
            data.SelectionStart = offset;
            data.SelectionEnd = offset;
            editor._pendingCursorLine = 0;
        }

        var cursorLine = 0;
        var end = Math.Min(data.CursorPos, data.BufTextLen);
        for (var index = 0; index < end; index++)
        {
            if (buffer[index] == '\n')
                cursorLine++;
        }

        editor._cursorLine = cursorLine;
        return 0;
    }

    private static int CountLines(string text)
    {
        var count = 1;
        foreach (var c in text)
        {
            if (c == '\n')
                count++;
        }

        return count;
    }

    /** Cached, so drawing the gutter doesn't format numbers every frame. */
    private static string GetNumberLabel(int number)
    {
        while (_numberLabels.Count <= number)
            _numberLabels.Add(_numberLabels.Count.ToString());

        return _numberLabels[number];
    }

    private const string PopupId = "##codeEditor";
    private const uint MaxCodeLength = 32000;
    private const int MaxVisibleProblemRows = 4;

    private const ImGuiWindowFlags PinnedWindowFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove
                                                       | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse
                                                       | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings
                                                       | ImGuiWindowFlags.NoDocking | ImGuiWindowFlags.AlwaysAutoResize;

    /** Unscaled size of the code area. */
    private static readonly Vector2 MinSize = new(280, 120);

    private static CodeEditorPopup _popup = new();
    private static readonly List<PinnedEditor> _pinnedEditors = [];

    /** Gives each pinned window its own ImGui id, so their fields and sizes don't mix. */
    private static int _pinnedWindowCount;

    /** An unpinned editor waiting for the parameter window to draw its input, which can only open the popup there. */
    private static ReopenRequest? _reopenRequest;

    /** The editor whose field is being drawn, for the text callback, which can't capture it without allocating. */
    private static CodeEditorPopup? _drawnEditor;

    private static readonly List<string> _numberLabels = [];
    private static readonly unsafe ImGuiInputTextCallback _textCallback = OnTextCallback;

    private Vector2 _size = new(560, 320);
    private bool _isResizing;
    private bool _isMoving;
    private bool _showCompiledSource;
    private Guid _instanceId;
    private Guid _inputId;
    private bool _hasUnfinishedEdit;

    private int _pendingCursorLine;
    private int _scrollToLine;
    private int _cursorLine;
    private int _followedCursorLine = -1;

    private readonly List<Problem> _problems = [];
    private IReadOnlyList<ShaderCompileFailures.Diagnostic>? _problemsDiagnostics;
    private string? _problemsStatusMessage;
    private int _problemsFirstLine;
    private int _problemsSnippetLineCount;
}
