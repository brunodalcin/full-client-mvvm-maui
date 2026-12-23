using System.Security.Claims;
using ClientHub.Api.Auth;
using ClientHub.Api.Data;
using ClientHub.Api.Infrastructure;
using ClientHub.Contracts;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace ClientHub.Api.Features.Dashboard;

public static class DashboardEndpoints
{
    private const int UpcomingDays = 7;
    private const int RowsPerList = 10;

    // One round trip for the whole screen. See docs/adr/0002-ef-core-for-writes-dapper-for-dashboard.md.
    private const string Sql = """
        SELECT count(*) FILTER (WHERE status = 'Lead')     AS leads,
               count(*) FILTER (WHERE status = 'Active')   AS active,
               count(*) FILTER (WHERE status = 'Inactive') AS inactive
        FROM clients
        WHERE archived_at IS NULL;

        SELECT count(*)
        FROM follow_ups
        WHERE status = 'Pending' AND due_on < @Today
          AND (@AssigneeId IS NULL OR assignee_id = @AssigneeId);

        SELECT f.id, f.client_id, c.first_name || ' ' || c.last_name AS client_name, f.title, f.due_on,
               u.display_name AS assignee_name
        FROM follow_ups f
        JOIN clients c ON c.id = f.client_id
        JOIN users u ON u.id = f.assignee_id
        WHERE f.status = 'Pending' AND f.due_on < @Today
          AND (@AssigneeId IS NULL OR f.assignee_id = @AssigneeId)
        ORDER BY f.due_on, f.id
        LIMIT @Rows;

        SELECT f.id, f.client_id, c.first_name || ' ' || c.last_name AS client_name, f.title, f.due_on,
               u.display_name AS assignee_name
        FROM follow_ups f
        JOIN clients c ON c.id = f.client_id
        JOIN users u ON u.id = f.assignee_id
        WHERE f.status = 'Pending' AND f.due_on BETWEEN @Today AND @Until
          AND (@AssigneeId IS NULL OR f.assignee_id = @AssigneeId)
        ORDER BY f.due_on, f.id
        LIMIT @Rows;

        SELECT i.client_id, c.first_name || ' ' || c.last_name AS client_name, i.type, i.summary,
               u.display_name AS author_name, i.occurred_at
        FROM interactions i
        JOIN clients c ON c.id = i.client_id
        JOIN users u ON u.id = i.author_id
        WHERE c.archived_at IS NULL
        ORDER BY i.occurred_at DESC, i.id
        LIMIT @Rows;
        """;

    public static void MapDashboard(this IEndpointRouteBuilder app) =>
        app.MapGet("/dashboard", Get)
            .WithTags("Dashboard")
            .WithSummary("Client counts, follow-ups that need attention and recent activity.");

    /// <param name="mine">Restricts the follow-ups, but not the counts or the activity, to the caller.</param>
    private static async Task<DashboardResponse> Get(
        ClaimsPrincipal user, ClientHubDbContext db, BusinessClock clock,
        bool mine = false, CancellationToken cancellationToken = default)
    {
        var parameters = new DynamicParameters(new { Rows = RowsPerList });
        parameters.Add("Today", clock.Today, System.Data.DbType.Date);
        parameters.Add("Until", clock.Today.AddDays(UpcomingDays), System.Data.DbType.Date);
        parameters.Add("AssigneeId", mine ? user.UserId() : null, System.Data.DbType.Guid);

        await using var results = await db.Database.GetDbConnection()
            .QueryMultipleAsync(new CommandDefinition(Sql, parameters, cancellationToken: cancellationToken));

        var counts = await results.ReadSingleAsync<Counts>();
        var overdueCount = await results.ReadSingleAsync<int>();
        var overdue = await results.ReadAsync<FollowUpRow>();
        var upcoming = await results.ReadAsync<FollowUpRow>();
        var activity = await results.ReadAsync<ActivityRow>();

        return new(
            counts.Leads, counts.Active, counts.Inactive, overdueCount,
            [.. overdue.Select(ToResponse)],
            [.. upcoming.Select(ToResponse)],
            [.. activity.Select(row => new DashboardActivity(
                row.ClientId, row.ClientName, row.Type, row.Summary, row.AuthorName, row.OccurredAt))]);
    }

    private static DashboardFollowUp ToResponse(FollowUpRow row) =>
        new(row.Id, row.ClientId, row.ClientName, row.Title, row.DueOn, row.AssigneeName);

    // Dapper fills these by column name, ignoring underscores and converting types as needed.
    private sealed class Counts
    {
        public int Leads { get; init; }
        public int Active { get; init; }
        public int Inactive { get; init; }
    }

    private sealed class FollowUpRow
    {
        public Guid Id { get; init; }
        public Guid ClientId { get; init; }
        public string ClientName { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public DateOnly DueOn { get; init; }
        public string AssigneeName { get; init; } = string.Empty;
    }

    private sealed class ActivityRow
    {
        public Guid ClientId { get; init; }
        public string ClientName { get; init; } = string.Empty;
        public InteractionType Type { get; init; }
        public string Summary { get; init; } = string.Empty;
        public string AuthorName { get; init; } = string.Empty;
        public DateTimeOffset OccurredAt { get; init; }
    }
}
