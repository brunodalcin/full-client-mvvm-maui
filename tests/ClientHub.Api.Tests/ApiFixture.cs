using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClientHub.Api.Data;
using ClientHub.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace ClientHub.Api.Tests;

/// <summary>
/// The real API over a real PostgreSQL, with only the clock replaced. The container is shared by the whole run;
/// each test class gets its own database, so classes run in parallel and can count rows.
/// </summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "Correct-Horse-1";
    public const string AdminEmail = "admin@test.dev";
    public const string AgentEmail = "agent@test.dev";

    private static readonly Lazy<Task<string>> PostgreSql = new(async () =>
    {
        // Lets the suite run where Docker is not available.
        if (Environment.GetEnvironmentVariable("CLIENTHUB_TEST_DB") is { Length: > 0 } existing)
            return existing;

        var container = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await container.StartAsync();
        return container.GetConnectionString();
    });

    private string _connectionString = string.Empty;

    /// <summary>15 June 2026, 09:00 in São Paulo.</summary>
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));

    public DateOnly Today { get; } = new(2026, 6, 15);

    public HttpClient Admin { get; private set; } = null!;
    public HttpClient Agent { get; private set; } = null!;
    public CurrentUser AdminUser { get; private set; } = null!;
    public CurrentUser AgentUser { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _connectionString = new NpgsqlConnectionStringBuilder(await PostgreSql.Value)
        {
            Database = $"clienthub_test_{Guid.NewGuid():N}",
            MaxPoolSize = 10,
        }.ConnectionString;

        await using (var scope = Services.CreateAsyncScope())
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            foreach (var (name, email, role) in new[] { ("Alice", AdminEmail, Roles.Admin), ("Bruno", AgentEmail, Roles.Agent) })
            {
                await roles.CreateAsync(new IdentityRole<Guid>(role));
                var user = new AppUser { DisplayName = name, UserName = email, Email = email };
                Assert.True((await users.CreateAsync(user, Password)).Succeeded);
                await users.AddToRoleAsync(user, role);
            }
        }

        (Admin, AdminUser) = await SignInAsync(AdminEmail);
        (Agent, AgentUser) = await SignInAsync(AgentEmail);
    }

    async Task IAsyncLifetime.DisposeAsync() => await base.DisposeAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:ClientHub", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Jwt:SigningKey", "a-key-that-only-exists-in-the-test-suite");
        builder.UseSetting("Auth:LoginAttemptsPerMinute", "1000"); // Every test signs in from the same address.
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
    }

    public async Task<(HttpClient Client, CurrentUser User)> SignInAsync(string email)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/auth/login", new LoginRequest(email, Password));
        response.EnsureSuccessStatusCode();
        var session = (await response.Content.ReadFromJsonAsync<SessionResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        return (client, session.User);
    }
}
