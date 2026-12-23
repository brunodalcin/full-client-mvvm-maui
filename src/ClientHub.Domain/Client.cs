namespace ClientHub.Domain;

/// <summary>
/// A person the team sells to, with the history and the promises attached to them.
/// Load <see cref="FollowUps"/> before calling <see cref="ChangeStatus"/> or <see cref="Archive"/>:
/// both cancel whatever is still pending.
/// </summary>
public sealed class Client
{
    private readonly List<Interaction> _interactions = [];
    private readonly List<FollowUp> _followUps = [];

    // Used by EF Core.
    private Client()
    {
    }

    public Client(ClientDetails details, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        Status = ClientStatus.Lead;
        CreatedAt = now;
        Apply(details);
    }

    public Guid Id { get; private init; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? Phone { get; private set; }
    public DateOnly BirthDate { get; private set; }
    public string Address { get; private set; } = string.Empty;
    public ClientStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset? ArchivedAt { get; private set; }

    public IReadOnlyList<Interaction> Interactions => _interactions;
    public IReadOnlyList<FollowUp> FollowUps => _followUps;

    public void UpdateDetails(ClientDetails details)
    {
        EnsureNotArchived();
        Apply(details);
    }

    public void ChangeStatus(ClientStatus target)
    {
        EnsureNotArchived();

        var allowed = (Status, target) is
            (ClientStatus.Lead, ClientStatus.Active) or
            (ClientStatus.Active, ClientStatus.Inactive) or
            (ClientStatus.Inactive, ClientStatus.Active);

        if (!allowed)
            throw new DomainRuleException("invalid_status_change", $"A client cannot go from {Status} to {target}.");

        Status = target;
        if (target == ClientStatus.Inactive)
            CancelPendingFollowUps();
    }

    public Interaction LogInteraction(InteractionType type, string? summary, Guid authorId, DateTimeOffset now)
    {
        EnsureNotArchived();

        var text = DomainValidationException.RequireText(summary, nameof(Interaction.Summary), Interaction.MaxSummaryLength);
        var interaction = new Interaction(Id, type, text, authorId, now);
        _interactions.Add(interaction);
        return interaction;
    }

    public FollowUp ScheduleFollowUp(string? title, DateOnly dueOn, Guid assigneeId, DateOnly today)
    {
        EnsureNotArchived();

        if (Status == ClientStatus.Inactive)
            throw new DomainRuleException("client_inactive", "Reactivate this client before scheduling a follow-up.");
        if (dueOn < today)
            throw new DomainRuleException("due_date_in_past", "A follow-up cannot be due in the past.");

        var text = DomainValidationException.RequireText(title, nameof(FollowUp.Title), FollowUp.MaxTitleLength);
        var followUp = new FollowUp(Id, text, dueOn, assigneeId);
        _followUps.Add(followUp);
        return followUp;
    }

    /// <summary>Archiving replaces deletion: the client leaves every list, the history stays.</summary>
    public void Archive(DateTimeOffset now)
    {
        EnsureNotArchived();
        ArchivedAt = now;
        CancelPendingFollowUps();
    }

    private void Apply(ClientDetails details)
    {
        FirstName = details.FirstName;
        LastName = details.LastName;
        Email = details.Email;
        Phone = details.Phone;
        BirthDate = details.BirthDate;
        Address = details.Address;
    }

    private void CancelPendingFollowUps() => _followUps.ForEach(followUp => followUp.Cancel());

    private void EnsureNotArchived()
    {
        if (ArchivedAt is not null)
            throw new DomainRuleException("client_archived", "This client is archived and can no longer be changed.");
    }
}
