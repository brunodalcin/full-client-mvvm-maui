using ClientHub.App.Core.Api;
using ClientHub.App.Core.ViewModels;
using ClientHub.Contracts;
using Microsoft.Extensions.Time.Testing;

namespace ClientHub.App.Core.Tests;

public class ClientDetailViewModelTests
{
    private readonly FakeApi _api = new();
    private readonly FakeNavigator _navigator = new();

    private async Task<ClientDetailViewModel> Open(ClientResponse client, FakeDialogs? dialogs = null)
    {
        _api.Client = client;
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
        var screen = new ClientDetailViewModel(_api, _navigator, dialogs ?? new FakeDialogs(), time);
        await screen.LoadCommand.ExecuteAsync(client.Id);
        _api.Calls.Clear();
        return screen;
    }

    [Theory]
    [InlineData(ClientStatus.Lead, "Activate", "status Active", true)]
    [InlineData(ClientStatus.Active, "Deactivate", "status Inactive", true)]
    [InlineData(ClientStatus.Inactive, "Reactivate", "status Active", false)]
    public async Task Offers_the_one_status_change_that_makes_sense(ClientStatus status, string label, string call, bool canSchedule)
    {
        var screen = await Open(FakeApi.NewClient(status));
        Assert.Equal(label, screen.StatusAction);
        Assert.Equal(canSchedule, screen.CanSchedule);

        await screen.ChangeStatusCommand.ExecuteAsync(null);

        Assert.Equal([call, "client"], _api.Calls);
    }

    [Fact]
    public async Task Asks_before_cancelling_open_follow_ups()
    {
        var dialogs = new FakeDialogs(answer: false);
        var screen = await Open(FakeApi.NewClient(ClientStatus.Active, FollowUpState.Overdue, FollowUpState.Completed), dialogs);
        Assert.Single(screen.OpenFollowUps);
        Assert.Single(screen.ClosedFollowUps);

        await screen.ChangeStatusCommand.ExecuteAsync(null);

        Assert.Equal(1, dialogs.Asked);
        Assert.Empty(_api.Calls);
    }

    [Fact]
    public async Task A_failed_note_keeps_what_was_typed()
    {
        var screen = await Open(FakeApi.NewClient());
        screen.NewInteractionSummary = "Long text";
        _api.FailNext = FakeApi.Offline;

        await screen.LogInteractionCommand.ExecuteAsync(null);

        Assert.Equal("Long text", screen.NewInteractionSummary);
        Assert.False(screen.CanRetry); // repeating a write is the user's decision
    }

    [Fact]
    public async Task Tapping_twice_logs_once()
    {
        var screen = await Open(FakeApi.NewClient());
        screen.NewInteractionSummary = "Hi";
        var gate = _api.Gate = new TaskCompletionSource();

        var first = screen.LogInteractionCommand.ExecuteAsync(null);
        var second = screen.LogInteractionCommand.ExecuteAsync(null);
        gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.Single(_api.Calls, "log Hi");
        Assert.Empty(screen.NewInteractionSummary);
    }

    [Fact]
    public async Task Follow_ups_default_to_tomorrow_and_to_me()
    {
        var screen = await Open(FakeApi.NewClient());
        Assert.Equal(FakeApi.Agent.Id, screen.NewFollowUpAssignee!.Id);
        Assert.False(screen.ScheduleFollowUpCommand.CanExecute(null));

        screen.NewFollowUpTitle = "Call";
        await screen.ScheduleFollowUpCommand.ExecuteAsync(null);

        Assert.Equal("schedule Call 2026-06-16", _api.Calls[0]);
    }

    [Fact]
    public async Task Shows_what_the_server_said_about_a_field()
    {
        var screen = await Open(FakeApi.NewClient());
        screen.NewInteractionSummary = "x";
        _api.FailNext = new ApiException(ApiFailure.Validation, "Check the fields.", fieldErrors: new Dictionary<string, string> { ["summary"] = "Too long." });

        await screen.LogInteractionCommand.ExecuteAsync(null);

        Assert.Equal("Too long.", screen.ErrorMessage);
    }

    [Fact]
    public async Task Archiving_goes_back_to_the_list()
    {
        var screen = await Open(FakeApi.NewClient());

        await screen.ArchiveCommand.ExecuteAsync(null);

        Assert.Equal(["archive"], _api.Calls);
        Assert.Equal(["back"], _navigator.Visited);
    }
}
