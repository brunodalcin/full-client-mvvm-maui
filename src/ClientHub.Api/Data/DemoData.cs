using ClientHub.Contracts;
using ClientHub.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ClientStatus = ClientHub.Domain.ClientStatus;
using InteractionType = ClientHub.Domain.InteractionType;

namespace ClientHub.Api.Data;

/// <summary>Fictional people for local use. Does nothing when the database already has users.</summary>
public static class DemoData
{
    public const string AdminEmail = "admin@clienthub.dev";
    public const string AgentEmail = "agent@clienthub.dev";
    public const string Password = "ClientHub#2026";

    private const int ClientCount = 40;

    private static readonly string[] FirstNames =
        ["Maria", "José", "Ana-Clara", "Liam", "Sofia", "Pedro", "Aoife", "Łukasz", "Camila", "Noah"];

    private static readonly string[] LastNames =
        ["Silva", "O'Brien", "Souza", "Kowalski", "Fernandes", "Müller", "Costa", "Rossi"];

    private static readonly (InteractionType Type, string Summary)[] History =
    [
        (InteractionType.Call, "Introduced the product. Interested, asked for pricing."),
        (InteractionType.Email, "Sent the proposal with the annual plan."),
        (InteractionType.Meeting, "Demo with the finance team. Main concern is onboarding time."),
        (InteractionType.Note, "Prefers to be contacted in the morning."),
        (InteractionType.Call, "Left a voicemail."),
        (InteractionType.Email, "Answered questions about the contract."),
    ];

    private static readonly string[] Promises =
        ["Send updated proposal", "Call to confirm the renewal", "Schedule a demo", "Check how onboarding is going"];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<ClientHubDbContext>();
        if (await db.Users.AnyAsync(cancellationToken))
            return;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var roles = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in new[] { Roles.Admin, Roles.Agent })
            Ensure(await roles.CreateAsync(new IdentityRole<Guid>(role)));

        var users = services.GetRequiredService<UserManager<AppUser>>();
        var admin = await CreateUserAsync(users, "Alice Admin", AdminEmail, Roles.Admin);
        var agent = await CreateUserAsync(users, "Diego Agent", AgentEmail, Roles.Agent);

        var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
        db.Clients.AddRange(Enumerable.Range(0, ClientCount).Select(index => CreateClient(index, [admin, agent], now)));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static Client CreateClient(int index, Guid[] team, DateTimeOffset now)
    {
        // A fixed seed per client keeps the demo identical on every machine.
        var random = new Random(index);
        var createdAt = now.AddDays(-random.Next(30, 180));
        var firstName = FirstNames[index % FirstNames.Length];
        var lastName = LastNames[(index * 3 + index / FirstNames.Length) % LastNames.Length];

        var details = ClientDetails.TryCreate(
            firstName, lastName, $"client{index + 1:00}@example.com", $"+55 11 9{random.Next(1000, 9999)}-{random.Next(1000, 9999)}",
            new DateOnly(random.Next(1955, 2004), random.Next(1, 13), random.Next(1, 29)),
            $"Rua das Flores, {random.Next(1, 900)}, São Paulo", Day(now), out _)!;
        var client = new Client(details, createdAt);

        if (index % 3 != 0)
            client.ChangeStatus(ClientStatus.Active);

        for (var i = random.Next(1, 5); i > 0; i--)
        {
            var (type, summary) = History[random.Next(History.Length)];
            client.LogInteraction(type, summary, team[random.Next(team.Length)], now.AddDays(-i * 6).AddMinutes(-random.Next(600)));
        }

        var done = client.ScheduleFollowUp(Promises[random.Next(Promises.Length)], Day(createdAt).AddDays(5), team[0], Day(createdAt));
        done.Complete(createdAt.AddDays(4));

        // From overdue to a couple of weeks ahead, so the dashboard has something to say.
        if (index % 2 == 0)
            client.ScheduleFollowUp(Promises[random.Next(Promises.Length)], Day(now).AddDays(random.Next(-8, 15)), team[index / 2 % 2], Day(createdAt));

        if (index % 7 == 1 && client.Status == ClientStatus.Active)
            client.ChangeStatus(ClientStatus.Inactive);

        return client;
    }

    private static DateOnly Day(DateTimeOffset moment) => DateOnly.FromDateTime(moment.UtcDateTime);

    private static async Task<Guid> CreateUserAsync(UserManager<AppUser> users, string name, string email, string role)
    {
        var user = new AppUser { DisplayName = name, UserName = email, Email = email };
        Ensure(await users.CreateAsync(user, Password));
        Ensure(await users.AddToRoleAsync(user, role));
        return user.Id;
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
