namespace T3.SystemUi;

public interface ICoreSystemUiService
{
    public void OpenWithDefaultApplication(string uri);

    /// <summary>
    /// Shows <paramref name="path"/> in the platform's file browser: a file is revealed selected
    /// inside its folder, a folder is opened. Use this instead of <see cref="OpenWithDefaultApplication"/>
    /// when the user wants to locate something rather than open it.
    /// </summary>
    public void RevealInFileBrowser(string path);

    public void ExitApplication();
    public void ExitThread();
    
    public ICursor Cursor { get; }
    void SetUnhandledExceptionMode(bool throwException);
}

public interface IMessageBoxProvider
{
    public T? ShowMessageBox<T>(string text, string title, Func<T, string> toString, params T[] buttons);
    public string? ShowMessageBox(string text, string title, params string[] buttons) => ShowMessageBox(text, title, str => str, buttons);
    public void ShowMessageBox(string text, string title);

    /// <summary>
    /// Shows a message with a collapsed "Show details" section. The first paragraph is drawn large, and the title only
    /// appears in the window's title bar.
    /// </summary>
    /// <param name="text">Drawn as Markdown where the host supports it.</param>
    /// <param name="details">Plain text. Tabs split a line into segments that are drawn muted, bold, faint, muted and
    /// faint, in this order.</param>
    /// <param name="clipboardText">What "Copy to clipboard" copies, e.g. more than the details show.</param>
    public string? ShowMessageBoxWithDetails(string text, string title, string details, string clipboardText, params string[] buttons);
    public void ShowMessageBox(string message);
}
