using ClientHub.App.Core.Api;
using ClientHub.App.Core.ViewModels;
using ClientHub.Contracts;

namespace ClientHub.App.Core.Tests;

public class LoginViewModelTests
{
    private readonly FakeApi _api = new();
    private readonly FakeNavigator _navigator = new();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Skips_login_only_when_the_last_session_is_good(bool canResume)
    {
        _api.CanResume = canResume;

        await new LoginViewModel(_api, _navigator).ResumeCommand.ExecuteAsync(null);

        Assert.Equal(canResume ? ["home"] : [], _navigator.Visited);
    }

    [Fact]
    public void Needs_email_and_password()
    {
        var screen = new LoginViewModel(_api, _navigator) { Email = "a@b.dev" };
        Assert.False(screen.LoginCommand.CanExecute(null));

        screen.Password = "secret";
        Assert.True(screen.LoginCommand.CanExecute(null));
    }

    [Fact]
    public async Task Wrong_password_stays_here_with_a_message()
    {
        _api.FailNext = new ApiException(ApiFailure.SessionEnded, "Email or password is incorrect.");
        var screen = new LoginViewModel(_api, _navigator) { Email = "a@b.dev", Password = "nope" };

        await screen.LoginCommand.ExecuteAsync(null);

        Assert.Equal("Email or password is incorrect.", screen.ErrorMessage);
        Assert.Empty(_navigator.Visited);
        Assert.True(screen.IsIdle);
    }
}

public class DashboardViewModelTests
{
    private static readonly DashboardFollowUp FollowUp =
        new(Guid.NewGuid(), Guid.NewGuid(), "Maria", "Call", new DateOnly(2026, 6, 15), "Bruno");

    private readonly FakeApi _api = new();
    private readonly FakeNavigator _navigator = new();

    [Fact]
    public async Task Offers_to_try_again_when_offline_and_recovers()
    {
        _api.FailNext = FakeApi.Offline;
        var screen = new DashboardViewModel(_api, _navigator);

        await screen.LoadCommand.ExecuteAsync(null);
        Assert.True(screen.HasError);
        Assert.True(screen.CanRetry);

        await screen.RetryCommand.ExecuteAsync(null);
        Assert.False(screen.HasError);
        Assert.NotNull(screen.Data);
    }

    [Fact]
    public async Task An_ended_session_leads_to_login()
    {
        _api.FailNext = new ApiException(ApiFailure.SessionEnded, "ended");

        await new DashboardViewModel(_api, _navigator).LoadCommand.ExecuteAsync(null);

        Assert.Equal(["login"], _navigator.Visited);
    }

    [Fact]
    public async Task Trying_again_after_a_failed_reload_does_not_complete_twice()
    {
        var screen = new DashboardViewModel(_api, _navigator);
        _api.FailAfter(calls: 1, FakeApi.Offline);

        await screen.CompleteCommand.ExecuteAsync(FollowUp);
        Assert.True(screen.CanRetry);
        await screen.RetryCommand.ExecuteAsync(null);

        Assert.Equal(["complete", "dashboard all", "dashboard all"], _api.Calls);
    }

    [Fact]
    public async Task Flipping_the_filter_while_loading_shows_the_latest_choice()
    {
        var screen = new DashboardViewModel(_api, _navigator);
        var gate = _api.Gate = new TaskCompletionSource();
        var first = screen.LoadCommand.ExecuteAsync(null);

        _api.Gate = null;
        var mine = _api.Dashboard = new DashboardResponse(9, 0, 0, 0, [], [], []);
        screen.OnlyMine = true;
        _api.Dashboard = new DashboardResponse(1, 0, 0, 0, [], [], []);
        gate.SetResult();
        await first;

        Assert.Same(mine, screen.Data);
        Assert.True(screen.IsIdle);
    }
}
