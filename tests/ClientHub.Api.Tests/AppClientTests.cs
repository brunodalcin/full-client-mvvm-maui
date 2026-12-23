using System.Text;
using ClientHub.App.Core;
using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using ClientHub.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace ClientHub.Api.Tests;

/// <summary>The client that ships in the app against the real API, so the two cannot drift apart.</summary>
public class AppClientTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private async Task<IClientHubApi> SignInAsync()
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(api.Clock);
        services.AddSingleton<ITokenStore, MemoryTokenStore>();
        services.AddAppCore(new Uri("http://localhost/"));
        services.AddHttpClient(HttpClientHubApi.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => api.Server.CreateHandler());

        var client = services.BuildServiceProvider().GetRequiredService<IClientHubApi>();
        await client.LoginAsync(ApiFixture.AdminEmail, ApiFixture.Password);
        return client;
    }

    [Fact]
    public async Task Walks_through_the_life_of_a_client()
    {
        var app = await SignInAsync();
        var id = await app.CreateClientAsync(ApiExtensions.NewClient(firstName: "José", lastName: "O'Brien"));

        api.Clock.Advance(TimeSpan.FromMinutes(20)); // forces a token renewal
        await app.ChangeStatusAsync(id, ClientStatus.Active);
        await app.LogInteractionAsync(id, new(InteractionType.Call, "Hello"));
        var me = (await app.GetUsersAsync()).Single(user => user.Id == app.CurrentUser!.Id);
        await app.ScheduleFollowUpAsync(id, new("Call back", api.Today, me.Id));

        var found = Assert.Single((await app.GetClientsAsync("josé o'b", ClientStatus.Active, 1)).Items);
        var client = await app.GetClientAsync(found.Id);
        Assert.Equal("Hello", Assert.Single(client.Interactions).Summary);

        await app.CompleteFollowUpAsync(Assert.Single(client.FollowUps).Id);
        Assert.Empty((await app.GetDashboardAsync(onlyMine: true)).Upcoming);

        await app.ArchiveClientAsync(id);
        var gone = await Assert.ThrowsAsync<ApiException>(() => app.GetClientAsync(id));
        Assert.Equal(ApiFailure.NotFound, gone.Failure);
    }

    [Fact]
    public async Task Understands_the_problems_the_api_reports()
    {
        var app = await SignInAsync();
        var id = await app.CreateClientAsync(ApiExtensions.NewClient("app@problems.dev"));

        var invalid = await Assert.ThrowsAsync<ApiException>(() => app.CreateClientAsync(new(null, "Silva", "x", null, null, "Rua A")));
        Assert.Equal("First name is required.", invalid.FieldErrors["FirstName"]);

        var taken = await Assert.ThrowsAsync<ApiException>(() => app.CreateClientAsync(ApiExtensions.NewClient("app@problems.dev")));
        Assert.Equal(ProblemCodes.EmailTaken, taken.Code);

        var stale = await Assert.ThrowsAsync<ApiException>(() => app.UpdateClientAsync(id, ApiExtensions.NewClient() with { Version = 1 }));
        Assert.Equal(ProblemCodes.StaleVersion, stale.Code);
    }

    [Fact]
    public async Task Imports_files_and_reads_the_report_of_bad_ones()
    {
        var app = await SignInAsync();
        const string header = "FirstName;LastName;Email;Phone;BirthDate;Address\n";
        var good = new PickedFile("good.csv", Encoding.UTF8.GetBytes(header + "Ana;Lima;ana@app.dev;;1990-01-31;Rua A"));
        var bad = new PickedFile("bad.csv", Encoding.UTF8.GetBytes(header + "Ana;Lima;;;1990-01-31;Rua A"));

        Assert.False((await app.PreviewImportAsync(good)).Imported);
        Assert.True((await app.ImportAsync(good)).Imported);
        Assert.Equal("Email", Assert.Single((await app.ImportAsync(bad)).Errors).Field);
    }

    private sealed class MemoryTokenStore : ITokenStore
    {
        private string? _token;

        public Task<string?> ReadAsync() => Task.FromResult(_token);

        public Task WriteAsync(string? refreshToken)
        {
            _token = refreshToken;
            return Task.CompletedTask;
        }
    }
}
