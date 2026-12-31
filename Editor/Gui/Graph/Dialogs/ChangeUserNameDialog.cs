#nullable enable
using ImGuiNET;
using T3.Editor.Compilation;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using T3.Editor.UiModel;

namespace T3.Editor.Gui.Dialogs;

/// <summary>
/// Confirms a new username from the settings. The username is the first part of every project's namespace, so the
/// dialog offers to move the existing projects along. That happens at the next start (see <see cref="ProjectRenaming"/>).
/// </summary>
internal sealed class ChangeUserNameDialog : ModalDialog
{
    internal void ShowNextFrame(string newUserName)
    {
        _oldUserName = UserSettings.Config.UserName;
        _newUserName = newUserName;
        _renameProjects = true;
        _resultMessage = null;
        ProjectRenaming.CollectProjectsOfUser(_oldUserName, _projects);
        _renameProjectsLabel = _projects.Count == 1 ? "Also rename my project" : $"Also rename my {_projects.Count} projects";

        _projectList = string.Empty;
        for (var index = 0; index < _projects.Count && index < MaxListedProjects; index++)
        {
            _projectList += _projects[index].CsProjectFile.RootNamespace + "\n";
        }

        if (_projects.Count > MaxListedProjects)
            _projectList += $"... and {_projects.Count - MaxListedProjects} more";

        ShowNextFrame();
    }

    public void Draw()
    {
        DialogSize = new Vector2(550, 280);
        if (BeginDialog("Change username"))
        {
            if (_resultMessage != null)
            {
                ImGui.TextWrapped(_resultMessage);
                FormInputs.AddVerticalSpace(8);
                if (ImGui.Button("Close"))
                    ImGui.CloseCurrentPopup();
            }
            else
            {
                DrawForm();
            }

            EndDialogContent();
        }

        EndDialog();
    }

    private void DrawForm()
    {
        ImGui.TextUnformatted(_oldUserName);
        ImGui.SameLine();
        Icon.ArrowRight.DrawAtCursor();
        ImGui.SameLine();
        ImGui.TextUnformatted(_newUserName);
        FormInputs.AddVerticalSpace();

        var hasProjects = _projects.Count > 0;
        FormInputs.SetIndentToLeft();
        if (hasProjects)
        {
            FormInputs.AddCheckBox(_renameProjectsLabel, ref _renameProjects, _projectList, isFlushLeft: true);
            FormInputs.AddHint(_renameProjects
                                   ? "Updates the namespaces of your projects. TiXL saves and restarts to apply it. "
                                     + "A backup of each project is kept, and restoring it undoes the rename."
                                   : "Your existing projects keep working under the old username. Only projects you create "
                                     + "from now on use the new one. TiXL saves and restarts.");
        }
        else
        {
            FormInputs.AddHint("New projects will use this username.");
        }

        FormInputs.SetIndentToParameters();

        var actionLabel = hasProjects ? "Change and Restart" : "Change";
        AlignCtaButtons("Cancel", actionLabel);
        if (CustomComponents.DrawCtaButton("Cancel", Icon.None, CustomComponents.ButtonStates.Default))
            ImGui.CloseCurrentPopup();

        ImGui.SameLine();
        if (!CustomComponents.DrawCtaButton(actionLabel, isEnabled: true))
            return;

        if (hasProjects)
        {
            _resultMessage = TryChangeAndRestart();
        }
        else
        {
            ApplyUserName();
            ImGui.CloseCurrentPopup();
        }
    }

    /// <summary>Returns a message only when something failed or the restart couldn't be triggered — success exits the process.</summary>
    private string TryChangeAndRestart()
    {
        // The restart exits without saving, so unsaved changes would be lost and missing from the backups.
        T3Ui.Save(false);

        if (_renameProjects && !ProjectRenaming.TryStageUserNameChange(_projects, _oldUserName, _newUserName, out var error))
            return error ?? "The projects could not be renamed.";

        ApplyUserName();
        EditorRestart.Require("Username");
        if (!EditorRestart.TryRestart())
            return "TiXL could not restart itself. Please restart it to finish changing the username.";

        // Unreachable in practice — the restart exits the application.
        return "Restarting...";
    }

    private void ApplyUserName()
    {
        UserSettings.Config.UserName = _newUserName;
        UserSettings.Save();
    }

    private const int MaxListedProjects = 15;

    private readonly List<EditableSymbolProject> _projects = [];
    private string _oldUserName = string.Empty;
    private string _newUserName = string.Empty;
    private string _renameProjectsLabel = string.Empty;
    private string _projectList = string.Empty;
    private bool _renameProjects = true;
    private string? _resultMessage;
}
