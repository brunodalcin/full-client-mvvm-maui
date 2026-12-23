namespace ClientHub.Api.Data;

/// <summary>
/// One link in a chain of refresh tokens. Each token works once; the next one keeps the same
/// <see cref="FamilyId"/>, so a replayed token exposes the whole chain and lets us revoke it.
/// Only the hash is stored.
/// </summary>
public sealed class RefreshToken
{
    public required string TokenHash { get; init; }
    public required Guid UserId { get; init; }
    public required Guid FamilyId { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public DateTimeOffset? RevokedAt { get; set; }
}
