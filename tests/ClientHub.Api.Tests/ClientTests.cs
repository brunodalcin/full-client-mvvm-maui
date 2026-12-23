using System.Net;
using System.Net.Http.Json;
using ClientHub.Contracts;
using static ClientHub.Api.Tests.ApiExtensions;

namespace ClientHub.Api.Tests;

public class ClientTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task A_created_client_can_be_read_back()
    {
        var id = await api.Agent.CreateClientAsync(NewClient("Maria@Example.com"));

        var client = await api.Agent.GetClientAsync(id);

        Assert.Equal("maria@example.com", client.Email);
        Assert.Equal(ClientStatus.Lead, client.Status);
        Assert.Equal(35, client.Age); // turns 36 tomorrow
    }

    [Fact]
    public async Task Invalid_data_is_reported_per_field()
    {
        var response = await api.Agent.PostAsJsonAsync("/clients", new SaveClientRequest("", "Silva", "nope", null, null, "Rua A"));

        await response.ShouldRejectFields("firstName", "email", "birthDate");
    }

    [Fact]
    public async Task Two_clients_cannot_share_an_email_until_one_is_archived()
    {
        var id = await api.Agent.CreateClientAsync(NewClient("shared@example.com"));

        var duplicate = await api.Agent.PostAsJsonAsync("/clients", NewClient("SHARED@example.com"));
        await duplicate.ShouldBeProblem(HttpStatusCode.Conflict, ProblemCodes.EmailTaken);

        await (await api.Admin.DeleteAsync($"/clients/{id}")).ShouldBe(HttpStatusCode.NoContent);
        await api.Agent.CreateClientAsync(NewClient("shared@example.com"));
    }

    [Fact]
    public async Task Editing_a_stale_copy_is_refused()
    {
        var id = await api.Agent.CreateClientAsync();
        var version = (await api.Agent.GetClientAsync(id)).Version;

        await (await api.Agent.PutAsJsonAsync($"/clients/{id}", NewClient(firstName: "First") with { Version = version }))
            .ShouldBe(HttpStatusCode.NoContent);
        await (await api.Admin.PutAsJsonAsync($"/clients/{id}", NewClient(firstName: "Second") with { Version = version }))
            .ShouldBeProblem(HttpStatusCode.Conflict, ProblemCodes.StaleVersion);

        Assert.Equal("First", (await api.Agent.GetClientAsync(id)).FirstName);
    }

    [Fact]
    public async Task Updating_without_a_version_is_refused()
    {
        var id = await api.Agent.CreateClientAsync();

        await (await api.Agent.PutAsJsonAsync($"/clients/{id}", NewClient())).ShouldRejectFields("version");
    }

    [Fact]
    public async Task Search_filters_and_pages()
    {
        foreach (var name in new[] { "Zara", "Zeca", "Zilda" })
            await api.Agent.CreateClientAsync(NewClient(firstName: name, lastName: "Paginada"));
        await api.Agent.ChangeStatusAsync(await api.Agent.CreateClientAsync(NewClient(firstName: "Zoe", lastName: "Paginada")), ClientStatus.Active);

        var second = await api.Agent.GetFromJsonAsync<Page<ClientSummary>>("/clients?search=paginada&pageSize=3&page=2");
        var active = await api.Agent.GetFromJsonAsync<Page<ClientSummary>>("/clients?search=zoe%20pag&status=Active");
        var wildcard = await api.Agent.GetFromJsonAsync<Page<ClientSummary>>("/clients?search=%25");

        Assert.Equal(4, second!.TotalItems);
        Assert.Equal(2, second.TotalPages);
        Assert.Equal("Zoe Paginada", Assert.Single(second.Items).FullName);
        Assert.Single(active!.Items);
        Assert.Empty(wildcard!.Items); // "%" is text to look for, not a pattern
    }

    [Fact]
    public async Task Only_admins_archive_and_archived_clients_disappear()
    {
        var id = await api.Agent.CreateClientAsync();

        await (await api.Agent.DeleteAsync($"/clients/{id}")).ShouldBe(HttpStatusCode.Forbidden);
        await (await api.Admin.DeleteAsync($"/clients/{id}")).ShouldBe(HttpStatusCode.NoContent);

        await (await api.Agent.GetAsync($"/clients/{id}")).ShouldBe(HttpStatusCode.NotFound);
        await (await api.Admin.DeleteAsync($"/clients/{id}")).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Interactions_keep_author_and_order()
    {
        var id = await api.Agent.CreateClientAsync();
        await (await api.Agent.PostAsJsonAsync($"/clients/{id}/interactions", new LogInteractionRequest(InteractionType.Call, " First ")))
            .ShouldBe(HttpStatusCode.Created);
        api.Clock.Advance(TimeSpan.FromSeconds(1));
        await api.Admin.PostAsJsonAsync($"/clients/{id}/interactions", new LogInteractionRequest(InteractionType.Email, "Second"));

        var client = await api.Agent.GetClientAsync(id);

        Assert.Equal([("Second", "Alice"), ("First", "Bruno")], client.Interactions.Select(i => (i.Summary, i.AuthorName)));
        await (await api.Agent.PostAsJsonAsync($"/clients/{id}/interactions", new LogInteractionRequest(InteractionType.Call, " ")))
            .ShouldRejectFields("summary");
    }

    [Fact]
    public async Task Deactivating_cancels_pending_follow_ups()
    {
        var id = await api.Agent.CreateClientAsync();
        await api.Agent.ChangeStatusAsync(id, ClientStatus.Active);
        await api.Agent.ScheduleAsync(id, api.Today, api.AgentUser.Id);

        await (await api.Agent.ChangeStatusAsync(id, ClientStatus.Inactive)).ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal(FollowUpState.Cancelled, Assert.Single((await api.Agent.GetClientAsync(id)).FollowUps).State);
        await (await api.Agent.ChangeStatusAsync(id, ClientStatus.Lead)).ShouldBeProblem(HttpStatusCode.Conflict, "invalid_status_change");
    }

    [Fact]
    public async Task A_follow_up_is_completed_once()
    {
        var id = await api.Agent.CreateClientAsync();
        var followUp = await api.Agent.ScheduleAsync(id, api.Today, api.AgentUser.Id);

        await (await api.Agent.PostAsync($"/follow-ups/{followUp}/complete", null)).ShouldBe(HttpStatusCode.NoContent);
        await (await api.Agent.PostAsync($"/follow-ups/{followUp}/complete", null)).ShouldBeProblem(HttpStatusCode.Conflict, "follow_up_closed");
        await (await api.Agent.PostAsync($"/follow-ups/{Guid.NewGuid()}/complete", null)).ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Follow_ups_need_a_known_assignee()
    {
        var id = await api.Agent.CreateClientAsync();

        await (await api.Agent.PostAsJsonAsync($"/clients/{id}/follow-ups", new ScheduleFollowUpRequest("Call", api.Today, Guid.NewGuid())))
            .ShouldRejectFields("assigneeId");
    }
}
