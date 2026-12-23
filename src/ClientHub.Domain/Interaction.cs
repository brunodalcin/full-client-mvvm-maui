namespace ClientHub.Domain;

public enum InteractionType
{
    Call,
    Email,
    Meeting,
    Note,
}

/// <summary>Something that happened with a client. History is append-only, so nothing here can change.</summary>
public sealed class Interaction
{
    public const int MaxSummaryLength = 2000;

    internal Interaction(Guid clientId, InteractionType type, string summary, Guid authorId, DateTimeOffset occurredAt)
    {
        Id = Guid.CreateVersion7(occurredAt);
        ClientId = clientId;
        Type = type;
        Summary = summary;
        AuthorId = authorId;
        OccurredAt = occurredAt;
    }

    public Guid Id { get; private init; }
    public Guid ClientId { get; private init; }
    public InteractionType Type { get; private init; }
    public string Summary { get; private init; }
    public Guid AuthorId { get; private init; }
    public DateTimeOffset OccurredAt { get; private init; }
}
