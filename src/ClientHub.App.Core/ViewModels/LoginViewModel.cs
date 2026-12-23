using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientHub.App.Core.ViewModels;

public sealed partial class LoginViewModel(IClientHubApi api, INavigator navigator) : ScreenViewModel(navigator)
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    public partial string Password { get; set; } = string.Empty;

    protected override bool EndsSession => false;

    private bool CanLogin => !string.IsNullOrWhiteSpace(Email) && Password.Length > 0;

    /// <summary>Skips this screen when the last session is still good.</summary>
    [RelayCommand]
    private Task Resume() => FetchAsync(async () =>
    {
        if (await api.ResumeAsync())
            await Navigator.GoToHomeAsync();
    });

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private Task Login() => ChangeAsync(async () =>
    {
        await api.LoginAsync(Email.Trim(), Password);
        Password = string.Empty;
        await Navigator.GoToHomeAsync();
    });
}
