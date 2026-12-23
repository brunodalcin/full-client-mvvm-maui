namespace ClientHub.Contracts;

public sealed record DashboardResponse(
    int Leads,
    int Active,
    int Inactive,
    int OverdueCount,
    IReadOnlyList<DashboardFollowUp> Overdue,
    IReadOnlyList<DashboardFollowUp> Upcoming,
    IReadOnlyList<DashboardActivity> RecentActivity);

public sealed record DashboardFollowUp(
    Guid Id, Guid ClientId, string ClientName, string Title, DateOnly DueOn, string AssigneeName);

public sealed record DashboardActivity(
    Guid ClientId, string ClientName, InteractionType Type, string Summary, string AuthorName, DateTimeOffset OccurredAt);
