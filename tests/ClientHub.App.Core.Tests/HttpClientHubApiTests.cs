using System.Net;
using System.Net.Http.Json;
using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using ClientHub.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ClientHub.App.Core.Tests;

/// <summary>Session renewal, retries and error translation, through the same registration the app uses.</summary>
public class HttpClientHubApiTests
{
    private readonly FakeTimeProvider _time = new(DateTimeOffset.UtcNow);
    private readonly FakeTokenStore _tokens = new();
    private readonly StubServer _server;
    private readonly IClientHubApi _api;

    public HttpClientHubApiTests()
    {
        _server = new StubServer(_time);
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(_time);
        services.AddSingleton<ITokenStore>(_tokens);
        services.AddAppCore(new Uri("http://server/"));
        services.AddHttpClient(HttpClientHubApi.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => _server);
        _api = services.BuildServiceProvider().GetRequiredService<IClientHubApi>();
    }

    private Task Login() => _api.LoginAsync("a@b.dev", "secret");

    [Fact]
    public async Task Login_stores_the_refresh_token_and_authorises_calls()
    {
        await Login();
        await _api.GetUsersAsync();

        Assert.Equal("refresh-1", _tokens.Token);
        Assert.Equal("Alice", _api.CurrentUser!.Name);
        Assert.Equal("access-1", _server.LastToken);
    }

    [Fact]
    public async Task Renews_before_expiry_once_for_many_calls()
    {
        await Login();
        _time.Advance(TimeSpan.FromMinutes(15));

        await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => _api.GetUsersAsync()));

        Assert.Equal(1, _server.Refreshes);
        Assert.Equal("refresh-2", _tokens.Token);
    }

    [Fact]
    public async Task Renews_when_the_server_refuses_a_token_that_looked_good()
    {
        await Login();
        _server.RefusedToken = "access-1";

        await _api.GetUsersAsync();

        Assert.Equal("access-2", _server.LastToken);
    }

    [Fact]
    public async Task A_refused_renewal_ends_the_session()
    {
        await Login();
        _server.RefusedToken = "access-1";
        _server.RefuseRefresh = true;

        var failure = await Assert.ThrowsAsync<ApiException>(() => _api.GetUsersAsync());

        Assert.Equal(ApiFailure.SessionEnded, failure.Failure);
        Assert.Null(_api.CurrentUser);
        Assert.Null(_tokens.Token);
    }

    [Fact]
    public async Task Being_offline_at_launch_keeps_the_stored_session()
    {
        _tokens.Token = "refresh-0";
        _server.Fail = _ => true;

        var failure = await Assert.ThrowsAsync<ApiException>(() => _api.ResumeAsync());

        Assert.Equal(ApiFailure.Unreachable, failure.Failure);
        Assert.Equal("refresh-0", _tokens.Token);
    }

    [Fact]
    public async Task Logout_works_offline()
    {
        await Login();
        _server.Fail = _ => true;

        await _api.LogoutAsync();

        Assert.Null(_tokens.Token);
        Assert.Null(_api.CurrentUser);
    }

    [Fact]
    public async Task Logout_wins_over_a_renewal_still_on_its_way()
    {
        await Login();
        _time.Advance(TimeSpan.FromMinutes(15));
        _server.HoldRefresh = new();
        var read = _api.GetUsersAsync();

        await _api.LogoutAsync();
        _server.HoldRefresh.SetResult();

        Assert.Equal(ApiFailure.SessionEnded, (await Assert.ThrowsAsync<ApiException>(() => read)).Failure);
        Assert.Null(_api.CurrentUser);
        Assert.Null(_tokens.Token);
    }

    [Fact]
    public async Task Repeats_failed_reads_but_never_writes()
    {
        await Login();
        var failures = 0;
        _server.Fail = request => request.RequestUri!.AbsolutePath != "/auth/refresh" && failures++ < 1;
        var read = _api.GetUsersAsync();
        // The pause between attempts runs on the fake clock.
        while (!read.IsCompleted)
        {
            _time.Advance(TimeSpan.FromMilliseconds(100));
            await Task.Delay(5);
        }
        await read;
        Assert.Equal(2, _server.Count("GET /users"));

        failures = 0;
        await Assert.ThrowsAsync<ApiException>(() => _api.CompleteFollowUpAsync(Guid.Empty));
        Assert.Equal(1, _server.Count($"POST /follow-ups/{Guid.Empty}/complete"));
    }

    [Fact]
    public async Task Translates_problems()
    {
        await Login();

        _server.Answer = () => Json(HttpStatusCode.BadRequest, """{"errors":{"firstName":["Required.","Too short."]}}""");
        var validation = await Assert.ThrowsAsync<ApiException>(() => _api.CompleteFollowUpAsync(Guid.Empty));
        Assert.Equal("Required.", validation.FieldErrors["FirstName"]);

        _server.Answer = () => Json(HttpStatusCode.Conflict, """{"detail":"Taken.","code":"email_taken"}""");
        var conflict = await Assert.ThrowsAsync<ApiException>(() => _api.CompleteFollowUpAsync(Guid.Empty));
        Assert.Equal((ApiFailure.Conflict, "Taken.", ProblemCodes.EmailTaken), (conflict.Failure, conflict.Message, conflict.Code));

        _server.Answer = () => new(HttpStatusCode.BadGateway) { Content = new StringContent("<html>") };
        var unexpected = await Assert.ThrowsAsync<ApiException>(() => _api.CompleteFollowUpAsync(Guid.Empty));
        Assert.Equal(ApiFailure.Unexpected, unexpected.Failure);
    }

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, null, "application/problem+json") };

    private sealed class StubServer(TimeProvider time) : HttpMessageHandler
    {
        private readonly List<string> _requests = [];
        private int _sessions;

        public int Refreshes => Count("POST /auth/refresh");
        public string? LastToken { get; private set; }
        public string? RefusedToken { get; set; }
        public bool RefuseRefresh { get; set; }
        public TaskCompletionSource? HoldRefresh { get; set; }
        public Func<HttpRequestMessage, bool> Fail { get; set; } = _ => false;
        public Func<HttpResponseMessage>? Answer { get; set; }

        public int Count(string request)
        {
            lock (_requests)
                return _requests.Count(r => r == request);
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            lock (_requests)
                _requests.Add($"{request.Method} {path}");
            await Task.Yield();

            if (Fail(request))
                throw new HttpRequestException("no route");
            if (path == "/auth/refresh" && HoldRefresh is { } hold)
                await hold.Task;
            if (path == "/auth/refresh" && RefuseRefresh)
                return new(HttpStatusCode.Unauthorized);
            if (path is "/auth/login" or "/auth/refresh")
            {
                var number = Interlocked.Increment(ref _sessions);
                return new(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new SessionResponse(
                        $"access-{number}", time.GetUtcNow().AddMinutes(15), $"refresh-{number}", FakeApi.Admin)),
                };
            }

            LastToken = request.Headers.Authorization?.Parameter;
            if (LastToken == RefusedToken)
                return new(HttpStatusCode.Unauthorized);
            if (Answer is not null)
                return Answer();
            return path == "/users"
                ? new(HttpStatusCode.OK) { Content = JsonContent.Create(Array.Empty<UserSummary>()) }
                : new(HttpStatusCode.NoContent);
        }
    }
}
