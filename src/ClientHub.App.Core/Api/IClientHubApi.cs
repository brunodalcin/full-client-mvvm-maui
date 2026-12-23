using ClientHub.App.Core.Platform;
using ClientHub.Contracts;

namespace ClientHub.App.Core.Api;

/// <summary>
/// Everything the app asks from the server. Callers never see tokens, retries or HTTP:
/// each method either returns its result or throws <see cref="ApiException"/>.
/// </summary>
public interface IClientHubApi
{
    /// <summary>Who is signed in, or null.</summary>
    CurrentUser? CurrentUser { get; }

    /// <summary>Picks up the session from the last launch. Returns false when the user has to sign in.</summary>
    Task<bool> ResumeAsync(CancellationToken cancellationToken = default);

    Task LoginAsync(string email, string password, CancellationToken cancellationToken = default);
    Task LogoutAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserSummary>> GetUsersAsync(CancellationToken cancellationToken = default);
    Task<DashboardResponse> GetDashboardAsync(bool onlyMine, CancellationToken cancellationToken = default);

    Task<Page<ClientSummary>> GetClientsAsync(string? search, ClientStatus? status, int page, CancellationToken cancellationToken = default);
    Task<ClientResponse> GetClientAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Guid> CreateClientAsync(SaveClientRequest request, CancellationToken cancellationToken = default);
    Task UpdateClientAsync(Guid id, SaveClientRequest request, CancellationToken cancellationToken = default);
    Task ChangeStatusAsync(Guid id, ClientStatus status, CancellationToken cancellationToken = default);
    Task ArchiveClientAsync(Guid id, CancellationToken cancellationToken = default);

    Task LogInteractionAsync(Guid clientId, LogInteractionRequest request, CancellationToken cancellationToken = default);
    Task ScheduleFollowUpAsync(Guid clientId, ScheduleFollowUpRequest request, CancellationToken cancellationToken = default);
    Task CompleteFollowUpAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ImportReport> PreviewImportAsync(PickedFile file, CancellationToken cancellationToken = default);

    /// <summary>Imports the file. A file with errors is a normal result, with <c>Imported</c> set to false.</summary>
    Task<ImportReport> ImportAsync(PickedFile file, CancellationToken cancellationToken = default);
}
