using System.Net.Http.Json;
using ClientHub.Contracts;

namespace ClientHub.Api.Tests;

public class DashboardTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Shows_what_needs_attention_today()
    {
        var lead = await api.Agent.CreateClientAsync();
        var active = await api.Agent.CreateClientAsync(ApiExtensions.NewClient(firstName: "Ana"));
        await api.Agent.ChangeStatusAsync(active, ClientStatus.Active);
        var archived = await api.Agent.CreateClientAsync();
        await api.Agent.ScheduleAsync(archived, api.Today, api.AgentUser.Id, "archived");
        await api.Admin.DeleteAsync($"/clients/{archived}");

        await api.Agent.ScheduleAsync(active, api.Today, api.AgentUser.Id, "today, Bruno");
        await api.Agent.ScheduleAsync(active, api.Today, api.AdminUser.Id, "today, Alice");
        await api.Agent.ScheduleAsync(lead, api.Today.AddDays(5), api.AgentUser.Id, "this week");
        await api.Agent.ScheduleAsync(lead, api.Today.AddDays(30), api.AgentUser.Id, "far away");
        await api.Agent.PostAsJsonAsync($"/clients/{lead}/interactions", new LogInteractionRequest(InteractionType.Meeting, "Demo"));

        // 23:30 in São Paulo is already tomorrow in UTC, but nothing is late yet.
        api.Clock.SetUtcNow(new DateTimeOffset(2026, 6, 16, 2, 30, 0, TimeSpan.Zero));
        var tonight = await Dashboard(mine: false);
        Assert.Equal(0, tonight.OverdueCount);
        Assert.Equal(3, tonight.Upcoming.Count);

        api.Clock.SetUtcNow(new DateTimeOffset(2026, 6, 16, 12, 0, 0, TimeSpan.Zero));
        var all = await Dashboard(mine: false);
        var mine = await Dashboard(mine: true);

        Assert.Equal((1, 1, 0), (all.Leads, all.Active, all.Inactive));
        Assert.Equal(2, all.OverdueCount);
        Assert.Equal("Ana Silva", all.Overdue[0].ClientName);
        Assert.Equal(api.Today, all.Overdue[0].DueOn);
        Assert.Equal("today, Bruno", Assert.Single(mine.Overdue).Title);
        Assert.Equal("this week", Assert.Single(all.Upcoming).Title);
        var activity = Assert.Single(all.RecentActivity);
        Assert.Equal((InteractionType.Meeting, "Bruno"), (activity.Type, activity.AuthorName));

        // The client page must agree with the dashboard about what is late.
        var (agent, _) = await api.SignInAsync(ApiFixture.AgentEmail);
        Assert.All((await agent.GetClientAsync(active)).FollowUps, f => Assert.Equal(FollowUpState.Overdue, f.State));
    }

    /// <summary>Signs in again, because moving the clock expires the fixture's tokens.</summary>
    private async Task<DashboardResponse> Dashboard(bool mine)
    {
        var (agent, _) = await api.SignInAsync(ApiFixture.AgentEmail);
        return (await agent.GetFromJsonAsync<DashboardResponse>($"/dashboard?mine={mine}"))!;
    }
}
