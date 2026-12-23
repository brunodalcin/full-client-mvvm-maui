using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ClientHub.Api.Data;
using ClientHub.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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
        var now = timeProvider.GetUtcNow();

        // A single conditional update, so two simultaneous uses of one token cannot both win.
        var used = await db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.RevokedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.RevokedAt, now), cancellationToken);

        var token = await db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (token is null)
            return null;

        if (used == 0)
        {
            logger.LogWarning("Refresh token replayed or expired for user {UserId}; revoking its session", token.UserId);
            await RevokeFamilyAsync(token.FamilyId, cancellationToken);
            return null;
        }

        var user = await users.FindByIdAsync(token.UserId.ToString());
        return user is null ? null : await IssueAsync(user, token.FamilyId, cancellationToken);
    }

    public async Task EndAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = Hash(refreshToken);
        var token = await db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (token is not null)
            await RevokeFamilyAsync(token.FamilyId, cancellationToken);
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
