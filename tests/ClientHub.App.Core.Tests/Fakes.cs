using ClientHub.App.Core.Api;
using ClientHub.App.Core.Platform;
using ClientHub.Contracts;

namespace ClientHub.App.Core.Tests;

/// <summary>
/// An API that answers with what the test prepared and records every call. Set <see cref="FailNext"/> to make
/// the next call throw, or <see cref="Gate"/> to hold calls until the test lets them through.
/// </summary>
internal sealed class FakeApi : IClientHubApi
{
    public static readonly CurrentUser Admin = new(Guid.NewGuid(), "Alice", "alice@test.dev", Roles.Admin);
    public static readonly CurrentUser Agent = new(Guid.NewGuid(), "Bruno", "bruno@test.dev", Roles.Agent);

    private int _callsBeforeFailure;

    public List<string> Calls { get; } = [];
    public ApiException? FailNext { get; set; }
    public TaskCompletionSource? Gate { get; set; }

    public CurrentUser? CurrentUser { get; set; } = Agent;
    public bool CanResume { get; set; }
    public ClientResponse Client { get; set; } = NewClient();
    public DashboardResponse Dashboard { get; set; } = new(0, 0, 0, 0, [], [], []);
    public ImportReport Report { get; set; } = new(1, 1, 0, [], [], false);
    public Func<string?, ClientStatus?, int, Page<ClientSummary>> Clients { get; set; } = (_, _, page) => new([], page, 20, 0);
    public SaveClientRequest? Saved { get; private set; }

    public static ApiException Offline => new(ApiFailure.Unreachable, "offline");

    public static ClientResponse NewClient(ClientStatus status = ClientStatus.Active, params FollowUpState[] followUps) => new(
        Guid.NewGuid(), "Maria", "Silva", "maria@example.com", null, new DateOnly(1990, 1, 31), 36, "Rua A, 10",
        status, DateTimeOffset.UnixEpoch, 7, [],
        [.. followUps.Select(state => new FollowUpResponse(Guid.NewGuid(), "Call", new DateOnly(2026, 6, 15), "Bruno", state, null))]);

    /// <summary>Lets some calls through before failing one.</summary>
    public void FailAfter(int calls, ApiException failure)
    {
        _callsBeforeFailure = calls;
        FailNext = failure;
    }

    private async Task<T> Answer<T>(string call, Func<T> answer)
    {
        Calls.Add(call);
        if (Gate is { } gate)
            await gate.Task;
        if (FailNext is { } failure && _callsBeforeFailure-- <= 0)
        {
            FailNext = null;
            throw failure;
        }
        return answer();
    }

    private Task Accept(string call) => Answer(call, () => true);

    public Task<bool> ResumeAsync(CancellationToken cancellationToken) => Answer("resume", () => CanResume);
    public Task LoginAsync(string email, string password, CancellationToken cancellationToken) => Accept($"login {email}");
    public Task LogoutAsync(CancellationToken cancellationToken) => Accept("logout");
    public Task<IReadOnlyList<UserSummary>> GetUsersAsync(CancellationToken cancellationToken) =>
        Answer<IReadOnlyList<UserSummary>>("users", () => [new(Admin.Id, Admin.Name), new(Agent.Id, Agent.Name)]);
    public Task<DashboardResponse> GetDashboardAsync(bool onlyMine, CancellationToken cancellationToken) =>
        Answer($"dashboard {(onlyMine ? "mine" : "all")}", () => Dashboard);
    public Task<Page<ClientSummary>> GetClientsAsync(string? search, ClientStatus? status, int page, CancellationToken cancellationToken) =>
        Answer($"clients '{search}' {status} {page}", () => Clients(search, status, page));
    public Task<ClientResponse> GetClientAsync(Guid id, CancellationToken cancellationToken) => Answer("client", () => Client);
    public Task<Guid> CreateClientAsync(SaveClientRequest request, CancellationToken cancellationToken) =>
        Answer("create", () => { Saved = request; return Guid.NewGuid(); });
    public Task UpdateClientAsync(Guid id, SaveClientRequest request, CancellationToken cancellationToken) =>
        Answer("update", () => Saved = request);
    public Task ChangeStatusAsync(Guid id, ClientStatus status, CancellationToken cancellationToken) => Accept($"status {status}");
    public Task ArchiveClientAsync(Guid id, CancellationToken cancellationToken) => Accept("archive");
    public Task LogInteractionAsync(Guid clientId, LogInteractionRequest request, CancellationToken cancellationToken) => Accept($"log {request.Summary}");
    public Task ScheduleFollowUpAsync(Guid clientId, ScheduleFollowUpRequest request, CancellationToken cancellationToken) =>
        Accept($"schedule {request.Title} {request.DueOn:yyyy-MM-dd}");
    public Task CompleteFollowUpAsync(Guid id, CancellationToken cancellationToken) => Accept("complete");
    public Task<ImportReport> PreviewImportAsync(PickedFile file, CancellationToken cancellationToken) => Answer("preview", () => Report);
    public Task<ImportReport> ImportAsync(PickedFile file, CancellationToken cancellationToken) => Answer("import", () => Report with { Imported = Report.ErrorCount == 0 });
}

internal sealed class FakeNavigator : INavigator
{
    public List<string> Visited { get; } = [];

    private Task Visit(string place)
    {
        Visited.Add(place);
        return Task.CompletedTask;
    }

    public Task GoToLoginAsync() => Visit("login");
    public Task GoToHomeAsync() => Visit("home");
    public Task OpenClientAsync(Guid clientId) => Visit($"client {clientId}");
    public Task OpenClientFormAsync(Guid? clientId) => Visit($"form {clientId}");
    public Task OpenImportAsync() => Visit("import");
    public Task GoBackAsync() => Visit("back");
}

internal sealed class FakeDialogs(bool answer = true) : IDialogs
{
    public int Asked { get; private set; }

    public Task<bool> ConfirmAsync(string title, string message, string accept)
    {
        Asked++;
        return Task.FromResult(answer);
    }
}

internal sealed class FakeFilePicker(PickedFile? file) : IFilePicker
{
    public Task<PickedFile?> PickCsvAsync() => Task.FromResult(file);
}

internal sealed class FakeTokenStore : ITokenStore
{
    public string? Token { get; set; }
    public Task<string?> ReadAsync() => Task.FromResult(Token);

    public Task WriteAsync(string? refreshToken)
    {
        Token = refreshToken;
        return Task.CompletedTask;
    }
}
