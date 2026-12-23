using ClientHub.App.Core.Platform;

namespace ClientHub.App.Platform;

public sealed class PageDialogs : IDialogs
{
    public Task<bool> ConfirmAsync(string title, string message, string accept) =>
        MainThread.InvokeOnMainThreadAsync(() =>
            Application.Current!.Windows[0].Page!.DisplayAlertAsync(title, message, accept, "Cancel"));
}
