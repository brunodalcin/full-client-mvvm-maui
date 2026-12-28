using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClientHub.App.Core.Platform;
using ClientHub.Contracts;

namespace ClientHub.App.Core.Api;

/// <summary>
/// Talks to the API over HTTP. Renews the access token when it is about to expire or is refused, and turns
/// every failure into an <see cref="ApiException"/>.
/// </summary>
public sealed class HttpClientHubApi(IHttpClientFactory httpClients, ITokenStore tokens, TimeProvider timeProvider) : IClientHubApi
{
    public const string HttpClientName = "ClientHub";

    private static readonly TimeSpan RenewBefore = TimeSpan.FromSeconds(30);

    // One renewal at a time: a refresh token works once, and a second use would end the session.
    private readonly SemaphoreSlim _renewal = new(1, 1);
    private SessionResponse? _session;

    public CurrentUser? CurrentUser => _session?.User;

    public async Task<bool> ResumeAsync(CancellationToken cancellationToken)
    {
        if (_session is not null)
            return true;

        var refreshToken = await tokens.ReadAsync();
        if (refreshToken is null)
            return false;

        try
        {
            await StartSessionAsync("auth/refresh", new RefreshRequest(refreshToken), cancellationToken);
            return true;
        }
        catch (ApiException exception) when (exception.Failure == ApiFailure.SessionEnded)
        {
            await tokens.WriteAsync(null);
            return false;
        }
    }

    public async Task LoginAsync(string email, string password, CancellationToken cancellationToken) =>
        await StartSessionAsync("auth/login", new LoginRequest(email, password), cancellationToken);

    public async Task LogoutAsync(CancellationToken cancellationToken)
    {
        var refreshToken = _session?.RefreshToken;
        await ForgetSessionAsync();

        if (refreshToken is null)
            return;

        try
        {
            using var response = await SendOnceAsync(
                () => JsonRequest(HttpMethod.Post, "auth/logout", new RefreshRequest(refreshToken)), null, cancellationToken);
        }
        catch (ApiException)
        {
            // Signing out must work offline. The token is gone from this device and expires on its own.
        }
    }

    public async Task<IReadOnlyList<UserSummary>> GetUsersAsync(CancellationToken cancellationToken) =>
        await GetAsync<List<UserSummary>>("users", cancellationToken);

    public Task<DashboardResponse> GetDashboardAsync(bool onlyMine, CancellationToken cancellationToken) =>
        GetAsync<DashboardResponse>($"dashboard?mine={(onlyMine ? "true" : "false")}", cancellationToken);

    public Task<Page<ClientSummary>> GetClientsAsync(string? search, ClientStatus? status, int page, CancellationToken cancellationToken)
    {
        var url = $"clients?page={page}";
        if (!string.IsNullOrWhiteSpace(search))
            url += $"&search={Uri.EscapeDataString(search.Trim())}";
        if (status is not null)
            url += $"&status={status}";
        return GetAsync<Page<ClientSummary>>(url, cancellationToken);
    }

    public Task<ClientResponse> GetClientAsync(Guid id, CancellationToken cancellationToken) =>
        GetAsync<ClientResponse>($"clients/{id}", cancellationToken);

    public async Task<Guid> CreateClientAsync(SaveClientRequest request, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(() => JsonRequest(HttpMethod.Post, "clients", request), cancellationToken);
        return (await ReadAsync<CreatedResponse>(response, cancellationToken)).Id;
    }

    public Task UpdateClientAsync(Guid id, SaveClientRequest request, CancellationToken cancellationToken) =>
        CommandAsync(HttpMethod.Put, $"clients/{id}", request, cancellationToken);

    public Task ChangeStatusAsync(Guid id, ClientStatus status, CancellationToken cancellationToken) =>
        CommandAsync(HttpMethod.Put, $"clients/{id}/status", new ChangeStatusRequest(status), cancellationToken);

    public Task ArchiveClientAsync(Guid id, CancellationToken cancellationToken) =>
        CommandAsync(HttpMethod.Delete, $"clients/{id}", null, cancellationToken);

    public Task LogInteractionAsync(Guid clientId, LogInteractionRequest request, CancellationToken cancellationToken) =>
        CommandAsync(HttpMethod.Post, $"clients/{clientId}/interactions", request, cancellationToken);

    public Task ScheduleFollowUpAsync(Guid clientId, ScheduleFollowUpRequest request, CancellationToken cancellationToken) =>
        CommandAsync(HttpMethod.Post, $"clients/{clientId}/follow-ups", request, cancellationToken);

    public Task CompleteFollowUpAsync(Guid id, CancellationToken cancellationToken) =>
        CommandAsync(HttpMethod.Post, $"follow-ups/{id}/complete", null, cancellationToken);

    public Task<ImportReport> PreviewImportAsync(PickedFile file, CancellationToken cancellationToken) =>
        UploadAsync("clients/import/preview", file, cancellationToken);

    public Task<ImportReport> ImportAsync(PickedFile file, CancellationToken cancellationToken) =>
        UploadAsync("clients/import", file, cancellationToken);

    private async Task<T> GetAsync<T>(string url, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(() => new HttpRequestMessage(HttpMethod.Get, url), cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    private async Task CommandAsync(HttpMethod method, string url, object? body, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(() => JsonRequest(method, url, body), cancellationToken);
    }

    private async Task<ImportReport> UploadAsync(string url, PickedFile file, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(
            () => new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new MultipartFormDataContent { { new ByteArrayContent(file.Content), "file", file.Name } },
            },
            cancellationToken,
            accepted: HttpStatusCode.UnprocessableEntity);
        return await ReadAsync<ImportReport>(response, cancellationToken);
    }

    /// <summary>Sends as the current user. Takes a factory because a request cannot be sent twice.</summary>
    private async Task<HttpResponseMessage> SendAsync(
        Func<HttpRequestMessage> createRequest, CancellationToken cancellationToken, HttpStatusCode? accepted = null)
    {
        var session = _session ?? throw SessionEnded();
        if (session.AccessTokenExpiresAt - timeProvider.GetUtcNow() < RenewBefore)
            session = await RenewAsync(session, cancellationToken);

        var response = await SendOnceAsync(createRequest, session.AccessToken, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // The device clock may be wrong, so the server has the last word on expiry.
            response.Dispose();
            session = await RenewAsync(session, cancellationToken);
            response = await SendOnceAsync(createRequest, session.AccessToken, cancellationToken);
        }

        if (response.IsSuccessStatusCode || response.StatusCode == accepted)
            return response;

        using (response)
            throw await ToExceptionAsync(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendOnceAsync(
        Func<HttpRequestMessage> createRequest, string? accessToken, CancellationToken cancellationToken)
    {
        using var request = createRequest();
        if (accessToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        try
        {
            return await httpClients.CreateClient(HttpClientName).SendAsync(request, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            throw new ApiException(ApiFailure.Unreachable, "Could not reach the server. Check your connection and try again.");
        }
    }

    private async Task<SessionResponse> RenewAsync(SessionResponse stale, CancellationToken cancellationToken)
    {
        await _renewal.WaitAsync(cancellationToken);
        try
        {
            // Someone else renewed, or signed out, while this call waited.
            if (!ReferenceEquals(_session, stale))
                return _session ?? throw SessionEnded();

            return await StartSessionAsync("auth/refresh", new RefreshRequest(stale.RefreshToken), cancellationToken, stale);
        }
        catch (ApiException exception) when (exception.Failure == ApiFailure.SessionEnded)
        {
            if (ReferenceEquals(_session, stale))
                await ForgetSessionAsync();
            throw;
        }
        finally
        {
            _renewal.Release();
        }
    }

    /// <param name="replaces">The session being renewed. If the user signs out before the answer, it is dropped.</param>
    private async Task<SessionResponse> StartSessionAsync(
        string url, object body, CancellationToken cancellationToken, SessionResponse? replaces = null)
    {
        using var response = await SendOnceAsync(() => JsonRequest(HttpMethod.Post, url, body), null, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw await ToExceptionAsync(response, cancellationToken);

        var session = await ReadAsync<SessionResponse>(response, cancellationToken);
        if (replaces is not null && !ReferenceEquals(_session, replaces))
            throw SessionEnded();

        _session = session;
        await tokens.WriteAsync(session.RefreshToken);
        return session;
    }

    private async Task ForgetSessionAsync()
    {
        _session = null;
        await tokens.WriteAsync(null);
    }

    private static HttpRequestMessage JsonRequest(HttpMethod method, string url, object? body) =>
        new(method, url) { Content = body is null ? null : JsonContent.Create(body, body.GetType()) };

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken) ?? throw Unexpected();
        }
        catch (JsonException)
        {
            throw Unexpected();
        }
    }

    private static async Task<ApiException> ToExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        Problem? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<Problem>(cancellationToken);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // Not written by our API: a proxy, for example. The status code still says enough.
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => SessionEnded(problem?.Detail),
            HttpStatusCode.Forbidden => new(ApiFailure.Forbidden, "You do not have permission to do this."),
            HttpStatusCode.NotFound => new(ApiFailure.NotFound, "This client no longer exists."),
            HttpStatusCode.Conflict => new(ApiFailure.Conflict, problem?.Detail ?? "The operation was refused.", problem?.Code),
            HttpStatusCode.BadRequest when problem?.Errors is { Count: > 0 } errors => new(
                ApiFailure.Validation,
                "Check the highlighted fields.",
                fieldErrors: errors.ToDictionary(e => e.Key, e => e.Value[0], StringComparer.OrdinalIgnoreCase)),
            HttpStatusCode.TooManyRequests => new(ApiFailure.Unexpected, "Too many attempts. Wait a minute and try again."),
            HttpStatusCode.RequestEntityTooLarge => new(ApiFailure.Unexpected, "The file is too large."),
            _ => Unexpected(),
        };
    }

    private static ApiException SessionEnded(string? message = null) =>
        new(ApiFailure.SessionEnded, message ?? "Your session has ended. Sign in again.");

    private static ApiException Unexpected() =>
        new(ApiFailure.Unexpected, "Something went wrong on the server. Try again in a moment.");

    private sealed record Problem(string? Detail, string? Code, Dictionary<string, string[]>? Errors);
}
