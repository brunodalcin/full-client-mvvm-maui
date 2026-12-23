using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using ClientHub.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientHub.App.Core.ViewModels;

public sealed partial class DashboardViewModel(IClientHubApi api, INavigator navigator) : ScreenViewModel(navigator)
{
    [ObservableProperty]
    public partial DashboardResponse? Data { get; private set; }

    [ObservableProperty]
    public partial bool OnlyMine { get; set; }

    public string Greeting => $"Hello, {api.CurrentUser?.Name}";

    [RelayCommand]
    private async Task Load()
    {
        var onlyMine = OnlyMine;
        await FetchAsync(async () =>
        {
            var data = await api.GetDashboardAsync(onlyMine);
            // The switch may have been flipped while this was loading.
            if (onlyMine == OnlyMine)
                Data = data;
        });
    }

    [RelayCommand]
    private async Task Complete(DashboardFollowUp followUp)
    {
        if (await ChangeAsync(() => api.CompleteFollowUpAsync(followUp.Id)))
            await Load();
    }

    [RelayCommand]
    private Task OpenClient(Guid clientId) => Navigator.OpenClientAsync(clientId);

    [RelayCommand]
    private async Task Logout()
    {
        await api.LogoutAsync();
        await Navigator.GoToLoginAsync();
    }

    partial void OnOnlyMineChanged(bool value) => _ = Load();
}
