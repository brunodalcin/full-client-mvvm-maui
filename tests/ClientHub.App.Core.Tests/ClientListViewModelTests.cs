using ClientHub.App.Core.ViewModels;
using ClientHub.Contracts;
using Microsoft.Extensions.Time.Testing;

namespace ClientHub.App.Core.Tests;

public class ClientListViewModelTests
{
    private readonly FakeApi _api = new();
    private readonly FakeTimeProvider _time = new();
    private readonly ClientListViewModel _screen;

    public ClientListViewModelTests()
    {
        _screen = new ClientListViewModel(_api, new FakeNavigator(), _time);
        _api.Clients = (search, _, page) => new([Named($"{search}{page}")], page, 1, 3);
    }

    private static ClientSummary Named(string name) => new(Guid.NewGuid(), name, "a@b.dev", null, ClientStatus.Lead);

    private string[] Shown => [.. _screen.Clients.Select(client => client.FullName)];

    [Fact]
    public async Task Loads_page_after_page_until_the_end()
    {
        await _screen.LoadCommand.ExecuteAsync(null);
        await _screen.LoadMoreCommand.ExecuteAsync(null);
        await _screen.LoadMoreCommand.ExecuteAsync(null);
        await _screen.LoadMoreCommand.ExecuteAsync(null);

        Assert.Equal(["1", "2", "3"], Shown);
        Assert.False(_screen.HasMore);
        Assert.Equal(3, _api.Calls.Count);
    }

    [Fact]
    public void Waits_for_a_pause_in_typing_before_searching()
    {
        foreach (var text in new[] { "m", "ma", "mar" })
        {
            _screen.Search = text;
            _time.Advance(TimeSpan.FromMilliseconds(100));
        }
        Assert.Empty(_api.Calls);

        _time.Advance(TimeSpan.FromMilliseconds(400));

        Assert.Equal(["clients 'mar'  1"], _api.Calls);
        Assert.Equal(["mar1"], Shown);
    }

    [Fact]
    public async Task A_slow_old_search_never_replaces_a_newer_one()
    {
        var gate = _api.Gate = new TaskCompletionSource();
        var old = _screen.LoadCommand.ExecuteAsync(null);
        _api.Gate = null;
        _screen.Search = "new";
        _time.Advance(TimeSpan.FromSeconds(1));

        gate.SetResult();
        await old;

        Assert.Equal(["new1"], Shown);
        Assert.True(_screen.IsIdle);
    }

    [Fact]
    public async Task Changing_the_filter_starts_over()
    {
        await _screen.LoadCommand.ExecuteAsync(null);

        _screen.Filter = _screen.Filters.Single(filter => filter.Status == ClientStatus.Active);

        Assert.Equal("clients '' Active 1", _api.Calls[^1]);
        Assert.Single(Shown);
    }

    [Fact]
    public async Task Says_when_nothing_was_found()
    {
        _api.Clients = (_, _, page) => new([], page, 20, 0);

        await _screen.LoadCommand.ExecuteAsync(null);

        Assert.True(_screen.IsEmpty);
    }

    [Fact]
    public void Only_admins_see_the_import()
    {
        Assert.False(_screen.CanImport);
        _api.CurrentUser = FakeApi.Admin;
        Assert.True(_screen.CanImport);
    }
}
