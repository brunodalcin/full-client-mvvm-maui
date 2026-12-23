namespace ClientHub.Api.Infrastructure;

/// <summary>
/// "Today" for the team, not for the server. Without this, a follow-up due today would show as overdue
/// every evening in São Paulo, because it is already tomorrow in UTC.
/// </summary>
public sealed class BusinessClock(TimeProvider timeProvider, IConfiguration configuration)
{
    private readonly TimeZoneInfo _timeZone =
        TimeZoneInfo.FindSystemTimeZoneById(configuration["Business:TimeZone"] ?? "UTC");

    public DateTimeOffset Now => timeProvider.GetUtcNow();

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Now, _timeZone).DateTime);
}
