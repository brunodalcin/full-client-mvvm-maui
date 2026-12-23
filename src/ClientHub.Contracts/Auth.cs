namespace ClientHub.Contracts;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Agent = "Agent";
}

public sealed record LoginRequest(string? Email, string? Password);

public sealed record RefreshRequest(string? RefreshToken);

public sealed record SessionResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    CurrentUser User);

public sealed record CurrentUser(Guid Id, string Name, string Email, string Role)
{
    public bool IsAdmin => Role == Roles.Admin;
}

public sealed record UserSummary(Guid Id, string Name);
