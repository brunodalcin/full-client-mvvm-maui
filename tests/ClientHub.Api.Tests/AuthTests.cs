using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClientHub.Api.Data;
using ClientHub.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ClientHub.Api.Tests;

public class AuthTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private async Task<SessionResponse> Login()
    {
        var response = await api.CreateClient().PostAsJsonAsync("/auth/login", new LoginRequest(ApiFixture.AgentEmail, ApiFixture.Password));
        await response.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<SessionResponse>())!;
    }

    private Task<HttpResponseMessage> Refresh(string token) =>
        api.CreateClient().PostAsJsonAsync("/auth/refresh", new RefreshRequest(token));

    private async Task<HttpStatusCode> CallWith(string accessToken)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return (await client.GetAsync("/clients")).StatusCode;
    }

    [Theory]
    [InlineData("/clients")]
    [InlineData("/dashboard")]
    [InlineData("/users")]
    public async Task Everything_but_auth_needs_a_session(string path) =>
        await (await api.CreateClient().GetAsync(path)).ShouldBe(HttpStatusCode.Unauthorized);

    [Theory]
    [InlineData(ApiFixture.AdminEmail, "wrong")]
    [InlineData("nobody@test.dev", ApiFixture.Password)]
    [InlineData(null, null)]
    public async Task Wrong_credentials_are_refused(string? email, string? password) =>
        await (await api.CreateClient().PostAsJsonAsync("/auth/login", new LoginRequest(email, password)))
            .ShouldBe(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task Login_says_who_the_user_is()
    {
        var session = await Login();

        Assert.Equal("Bruno", session.User.Name);
        Assert.False(session.User.IsAdmin);
    }

    [Fact]
    public async Task Access_tokens_expire_and_a_refresh_renews_them()
    {
        var session = await Login();
        Assert.Equal(HttpStatusCode.OK, await CallWith(session.AccessToken));

        api.Clock.Advance(TimeSpan.FromMinutes(16));
        Assert.Equal(HttpStatusCode.Unauthorized, await CallWith(session.AccessToken));

        var renewed = await (await Refresh(session.RefreshToken)).Content.ReadFromJsonAsync<SessionResponse>();
        Assert.Equal(HttpStatusCode.OK, await CallWith(renewed!.AccessToken));
    }

    [Fact]
    public async Task Replaying_a_refresh_token_ends_the_whole_session()
    {
        var stolen = (await Login()).RefreshToken;
        var next = (await (await Refresh(stolen)).Content.ReadFromJsonAsync<SessionResponse>())!.RefreshToken;

        await (await Refresh(stolen)).ShouldBe(HttpStatusCode.Unauthorized);
        await (await Refresh(next)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var token = (await Login()).RefreshToken;

        await (await api.CreateClient().PostAsJsonAsync("/auth/logout", new RefreshRequest(token))).ShouldBe(HttpStatusCode.NoContent);

        await (await Refresh(token)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Using_a_refresh_token_twice_at_once_leaves_no_live_session()
    {
        for (var attempt = 0; attempt < RaceAttempts; attempt++)
        {
            var token = (await Login()).RefreshToken;

            var answers = await Task.WhenAll(Refresh(token), Refresh(token));

            await ShouldHaveNoLiveSuccessor(answers);
        }
    }

    [Fact]
    public async Task Logging_out_during_a_refresh_leaves_no_live_session()
    {
        for (var attempt = 0; attempt < RaceAttempts; attempt++)
        {
            var token = (await Login()).RefreshToken;

            var refresh = Refresh(token);
            await Task.WhenAll(refresh, api.CreateClient().PostAsJsonAsync("/auth/logout", new RefreshRequest(token)));

            await ShouldHaveNoLiveSuccessor(await refresh);
        }
    }

    [Fact]
    public async Task Refusing_a_login_costs_the_same_whether_or_not_the_account_exists()
    {
        var hasher = new CountingHasher();
        var client = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IPasswordHasher<AppUser>>(hasher))).CreateClient();

        async Task<int> ChecksFor(string email)
        {
            var before = hasher.Checks;
            await (await client.PostAsJsonAsync("/auth/login", new LoginRequest(email, "wrong"))).ShouldBe(HttpStatusCode.Unauthorized);
            return hasher.Checks - before;
        }

        Assert.Equal(1, await ChecksFor("nobody@test.dev"));
        for (var attempt = 0; attempt < 6; attempt++) // The account is locked after the fifth.
            Assert.Equal(1, await ChecksFor(ApiFixture.AdminEmail));
    }

    [Fact]
    public async Task Too_many_logins_from_one_address_are_refused()
    {
        var client = api.WithWebHostBuilder(builder => builder.UseSetting("Auth:LoginAttemptsPerMinute", "3")).CreateClient();
        Task<HttpResponseMessage> Attempt(string email) =>
            client.PostAsJsonAsync("/auth/login", new LoginRequest(email, "wrong"));

        foreach (var email in new[] { "a@test.dev", "b@test.dev", "c@test.dev" })
            await (await Attempt(email)).ShouldBe(HttpStatusCode.Unauthorized);

        await (await Attempt("d@test.dev")).ShouldBe(HttpStatusCode.TooManyRequests);
    }

    private const int RaceAttempts = 25;

    private async Task ShouldHaveNoLiveSuccessor(params HttpResponseMessage[] refreshes)
    {
        foreach (var refresh in refreshes.Where(response => response.IsSuccessStatusCode))
        {
            var next = (await refresh.Content.ReadFromJsonAsync<SessionResponse>())!.RefreshToken;
            await (await Refresh(next)).ShouldBe(HttpStatusCode.Unauthorized);
        }
    }

    private sealed class CountingHasher : PasswordHasher<AppUser>
    {
        public int Checks { get; private set; }

        public override PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
        {
            Checks++;
            return base.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }
}
