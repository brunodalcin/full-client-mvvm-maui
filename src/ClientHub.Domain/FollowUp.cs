namespace ClientHub.Domain;

public enum FollowUpStatus
{
    Pending,
    Completed,
    Cancelled,
}

/// <summary>A promise to get back to a client by a given day.</summary>
public sealed class FollowUp
{
    public const int MaxTitleLength = 200;

    internal FollowUp(Guid clientId, string title, DateOnly dueOn, Guid assigneeId)
    {
        Id = Guid.CreateVersion7();
        ClientId = clientId;
        Title = title;
        DueOn = dueOn;
        AssigneeId = assigneeId;
        Status = FollowUpStatus.Pending;
    }

    public Guid Id { get; private init; }
    public Guid ClientId { get; private init; }
    public string Title { get; private init; }
    public DateOnly DueOn { get; private init; }
    public Guid AssigneeId { get; private init; }
    public FollowUpStatus Status { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    /// <summary>Overdue is a fact about today, not a stored status. A follow-up due today is still on time.</summary>
    public bool IsOverdue(DateOnly today) => Status == FollowUpStatus.Pending && DueOn < today;

    public void Complete(DateTimeOffset now)
    {
        if (Status != FollowUpStatus.Pending)
            throw new DomainRuleException("follow_up_closed", $"This follow-up is already {Status.ToString().ToLowerInvariant()}.");

        Status = FollowUpStatus.Completed;
        CompletedAt = now;
    }

    internal void Cancel()
    {
        if (Status == FollowUpStatus.Pending)
            Status = FollowUpStatus.Cancelled;
    }
}
