using System.Collections.ObjectModel;
using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using ClientHub.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClientHub.App.Core.ViewModels;

/// <summary>A choice in the status filter. A null status means every client.</summary>
public sealed record StatusFilter(string Label, ClientStatus? Status);

public sealed partial class ClientListViewModel : ScreenViewModel
{
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(350);

    private readonly IClientHubApi _api;
    private readonly TimeProvider _timeProvider;
    private CancellationTokenSource _currentSearch = new();
    private int _page;

    public ClientListViewModel(IClientHubApi api, INavigator navigator, TimeProvider timeProvider) : base(navigator)
    {
        _api = api;
        _timeProvider = timeProvider;
        Filter = Filters[0];
    }

    public IReadOnlyList<StatusFilter> Filters { get; } =
    [
        new("All", null),
        new("Leads", ClientStatus.Lead),
        new("Active", ClientStatus.Active),
        new("Inactive", ClientStatus.Inactive),
    ];

    public ObservableCollection<ClientSummary> Clients { get; } = [];

    [ObservableProperty]
    public partial string Search { get; set; } = string.Empty;

    [ObservableProperty]
    public partial StatusFilter? Filter { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial int TotalClients { get; private set; }

    public string Heading => Wording.Count(TotalClients, "client");

    [ObservableProperty]
    public partial bool HasMore { get; private set; }

    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    public bool CanImport => _api.CurrentUser?.IsAdmin == true;

    [RelayCommand]
    private Task Load() => SearchAsync(TimeSpan.Zero);

    [RelayCommand]
    private Task LoadMore() => HasMore && IsIdle ? FetchAsync(() => LoadPageAsync(_page + 1, _currentSearch.Token)) : Task.CompletedTask;

    [RelayCommand]
    private Task OpenClient(ClientSummary client) => Navigator.OpenClientAsync(client.Id);

    [RelayCommand]
    private Task AddClient() => Navigator.OpenClientFormAsync();

    [RelayCommand]
    private Task Import() => Navigator.OpenImportAsync();

    partial void OnSearchChanged(string value) => _ = SearchAsync(TypingPause);

    partial void OnFilterChanged(StatusFilter? value)
    {
        // Also raised by the constructor, before there is a screen to fill.
        if (_page > 0)
            _ = SearchAsync(TimeSpan.Zero);
    }

    /// <summary>Starts over from the first page. A newer search always wins, whatever order the answers arrive in.</summary>
    private async Task SearchAsync(TimeSpan delay)
    {
        // Synchronous on purpose: awaiting here would let two quick keystrokes both think they are the latest.
        _currentSearch.Cancel();
        _currentSearch = new CancellationTokenSource();
        var cancellationToken = _currentSearch.Token;
        HasMore = false; // The next page of the old search must not end up in the new one.

        try
        {
            await Task.Delay(delay, _timeProvider, cancellationToken);
            await FetchAsync(() => LoadPageAsync(1, cancellationToken));
        }
        catch (OperationCanceledException)
        {
            // Replaced by a newer search.
        }
    }

    private async Task LoadPageAsync(int page, CancellationToken cancellationToken)
    {
        var result = await _api.GetClientsAsync(Search, Filter?.Status, page, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        if (page == 1)
            Clients.Clear();
        foreach (var client in result.Items)
            Clients.Add(client);

        _page = page;
        TotalClients = result.TotalItems;
        HasMore = page < result.TotalPages;
        IsEmpty = Clients.Count == 0;
    }
}
