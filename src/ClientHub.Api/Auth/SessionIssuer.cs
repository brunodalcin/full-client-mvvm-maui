using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ClientHub.Api.Data;
using ClientHub.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ClientHub.Api.Auth;

/// <summary>Owns the life of a session: a short access token plus a refresh token that rotates on every use.</summary>
public sealed class SessionIssuer(
    ClientHubDbContext db,
    UserManager<AppUser> users,
    IOptions<JwtOptions> options,
    TimeProvider timeProvider,
    ILogger<SessionIssuer> logger)
{
    public Task<SessionResponse> StartAsync(AppUser user, CancellationToken cancellationToken) =>
        IssueAsync(user, familyId: Guid.NewGuid(), cancellationToken);

    /// <summary>Trades a refresh token for a new session, or returns null when it is no longer good.</summary>
    public async Task<SessionResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = Hash(refreshToken);
        var token = await FindAsync(hash, cancellationToken);
        if (token is null)
            return null;

        await using var transaction = await LockFamilyAsync(token.FamilyId, cancellationToken);

        // Only now, holding the lock, is it safe to ask whether the token is still good.
        var now = timeProvider.GetUtcNow();
        var used = await db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.RevokedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.RevokedAt, now), cancellationToken);

        if (used == 0)
        {
            logger.LogWarning("Refresh token replayed or expired for user {UserId}; revoking its session", token.UserId);
            await RevokeFamilyAsync(token.FamilyId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var user = await users.FindByIdAsync(token.UserId.ToString());
        if (user is null)
            return null;

        var session = await IssueAsync(user, token.FamilyId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return session;
    }

    public async Task EndAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var token = await FindAsync(Hash(refreshToken), cancellationToken);
        if (token is null)
            return;

        await using var transaction = await LockFamilyAsync(token.FamilyId, cancellationToken);
        await RevokeFamilyAsync(token.FamilyId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private Task<RefreshToken?> FindAsync(string hash, CancellationToken cancellationToken) =>
        db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

    /// <summary>
    /// Makes whatever happens to one session happen in turn, until the transaction ends. Otherwise a logout or a
    /// replay could revoke the session just before a simultaneous refresh adds a token to it, which would live on.
    /// </summary>
    private async Task<IDbContextTransaction> LockFamilyAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({familyId.ToString()}, 0))", cancellationToken);
        return transaction;
    }

    private async Task<SessionResponse> IssueAsync(AppUser user, Guid familyId, CancellationToken cancellationToken)
    {
        var jwt = options.Value;
        var now = timeProvider.GetUtcNow();
        var role = (await users.GetRolesAsync(user)).Single();
        var expiresAt = now.AddMinutes(jwt.AccessTokenMinutes);

        var accessToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            Subject = new ClaimsIdentity([new("sub", user.Id.ToString()), new("role", role)]),
            SigningCredentials = new(jwt.SecurityKey, SecurityAlgorithms.HmacSha256),
        });

        var refreshToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        db.RefreshTokens.Add(new RefreshToken
        {
            TokenHash = Hash(refreshToken),
            UserId = user.Id,
            FamilyId = familyId,
            ExpiresAt = now.AddDays(jwt.RefreshTokenDays),
        });
        await db.SaveChangesAsync(cancellationToken);

        return new(accessToken, expiresAt, refreshToken, new(user.Id, user.DisplayName, user.Email!, role));
    }

    private Task RevokeFamilyAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        return db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.RevokedAt, now), cancellationToken);
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
