#nullable enable
using ImGuiNET;
using T3.Editor.Gui.Input;
using T3.Editor.Gui.Styling;
using T3.Editor.Gui.UiHelpers;
using GraphUtils = T3.Editor.UiModel.Helpers.GraphUtils;

namespace T3.Editor.Gui.Dialog;

internal sealed class UserNameDialog : ModalDialog
{
    private string _userName = string.Empty;

    protected override void OnShowNextFrame() => _userName = UserSettings.Config.UserName;

    internal void Draw()
    {
        DialogSize = new Vector2(600, 300);
        
        if (BeginDialog("Edit username"))
        {
            FormInputs.AddSectionHeader("Welcome to TiXL.");
            ImGui.TextUnformatted("Enter your nickname to group your projects into a namespace.");
            
            FormInputs.AddVerticalSpace();

            var isValidProjectName = GraphUtils.IsValidProjectName(_userName);
            var warning = isValidProjectName
                              ? null
                              : GraphUtils.InvalidIdentifierWarning;

            FormInputs.AddStringInput("Username",
                                      ref _userName!,
                                      "Nickname",
                                      warning,
                                      "Your nickname should be short. It becomes part of the C# namespace of new projects.",
                                      UserSettings.UndefinedUserName,
                                      ImGui.IsWindowAppearing());

            FormInputs.AddVerticalSpace();
            FormInputs.ApplyIndent();

            AlignCtaButtons("Okay");
            if (CustomComponents.DrawCtaButton("Okay", isValidProjectName))
            {
                try
                {
                    UserSettings.Config.UserName = _userName;
                }
                catch (Exception e)
                {
                    Log.Error($"Error while renaming user {e}");
                }
                UserSettings.Save();

                ImGui.CloseCurrentPopup();
            }

            EndDialogContent();
        }

        EndDialog();
    }
}