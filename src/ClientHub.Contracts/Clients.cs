using System.Text.Json.Serialization;

namespace ClientHub.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<ClientStatus>))]
public enum ClientStatus
{
    Lead,
    Active,
    Inactive,
}

[JsonConverter(typeof(JsonStringEnumConverter<InteractionType>))]
public enum InteractionType
{
    Call,
    Email,
    Meeting,
    Note,
}

/// <summary>Unlike the stored status, this one already accounts for today's date.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FollowUpState>))]
public enum FollowUpState
{
    Pending,
    Overdue,
    Completed,
    Cancelled,
}

public sealed record Page<T>(IReadOnlyList<T> Items, int PageNumber, int PageSize, int TotalItems)
{
    public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
}

public sealed record ClientSummary(Guid Id, string FullName, string Email, string? Phone, ClientStatus Status);

public sealed record ClientResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    DateOnly BirthDate,
    int Age,
    string Address,
    ClientStatus Status,
    DateTimeOffset CreatedAt,
    uint Version,
    IReadOnlyList<InteractionResponse> Interactions,
    IReadOnlyList<FollowUpResponse> FollowUps);

public sealed record InteractionResponse(
    Guid Id, InteractionType Type, string Summary, string AuthorName, DateTimeOffset OccurredAt);

public sealed record FollowUpResponse(
    Guid Id, string Title, DateOnly DueOn, string AssigneeName, FollowUpState State, DateTimeOffset? CompletedAt);

/// <param name="Version">
/// The version that was read before editing. Required on update, so that two people editing the same client
/// cannot silently overwrite each other. Ignored on create.
/// </param>
public sealed record SaveClientRequest(
    string? FirstName,
    string? LastName,
    string? Email,
    string? Phone,
    DateOnly? BirthDate,
    string? Address,
    uint? Version = null);

public sealed record ChangeStatusRequest(ClientStatus Status);

public sealed record LogInteractionRequest(InteractionType Type, string? Summary);

public sealed record ScheduleFollowUpRequest(string? Title, DateOnly DueOn, Guid AssigneeId);

public sealed record CreatedResponse(Guid Id);
