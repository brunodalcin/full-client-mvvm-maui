using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClientHub.Contracts;

namespace ClientHub.Api.Tests;

internal static class ApiExtensions
{
    public static SaveClientRequest NewClient(string? email = null, string firstName = "Maria", string lastName = "Silva") =>
        new(firstName, lastName, email ?? $"{Guid.NewGuid():N}@example.com", null, new DateOnly(1990, 6, 16), "Rua A, 10");

    public static async Task<Guid> CreateClientAsync(this HttpClient api, SaveClientRequest? request = null)
    {
        var response = await api.PostAsJsonAsync("/clients", request ?? NewClient());
        await response.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<CreatedResponse>())!.Id;
    }

    public static async Task<ClientResponse> GetClientAsync(this HttpClient api, Guid id) =>
        (await api.GetFromJsonAsync<ClientResponse>($"/clients/{id}"))!;

    public static Task<HttpResponseMessage> ChangeStatusAsync(this HttpClient api, Guid id, ClientStatus status) =>
        api.PutAsJsonAsync($"/clients/{id}/status", new ChangeStatusRequest(status));

    public static async Task<Guid> ScheduleAsync(this HttpClient api, Guid clientId, DateOnly dueOn, Guid assignee, string title = "Call back")
    {
        var response = await api.PostAsJsonAsync($"/clients/{clientId}/follow-ups", new ScheduleFollowUpRequest(title, dueOn, assignee));
        await response.ShouldBe(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<CreatedResponse>())!.Id;
    }

    /// <summary>Asserts the status and shows the body when it is not the expected one.</summary>
    public static async Task ShouldBe(this HttpResponseMessage response, HttpStatusCode expected)
    {
        if (response.StatusCode != expected)
            Assert.Fail($"Expected {expected} but got {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    public static async Task ShouldBeProblem(this HttpResponseMessage response, HttpStatusCode expected, string code)
    {
        await response.ShouldBe(expected);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, problem.GetProperty("code").GetString());
    }

    public static async Task ShouldRejectFields(this HttpResponseMessage response, params string[] fields)
    {
        await response.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(fields.Order(), problem.GetProperty("errors").EnumerateObject().Select(p => p.Name).Order());
    }
}
