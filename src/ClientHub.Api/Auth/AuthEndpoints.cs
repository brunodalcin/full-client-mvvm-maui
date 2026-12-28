using System.Security.Claims;
using ClientHub.Api.Data;
using ClientHub.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace ClientHub.Api.Auth;

public static class AuthEndpoints
{
    // Stands in for an account that does not exist, so refusing it takes as long as refusing a real one.
    private static readonly AppUser Nobody = new() { DisplayName = "Nobody" };
    private static readonly string NobodysPasswordHash =
        new PasswordHasher<AppUser>().HashPassword(Nobody, Guid.NewGuid().ToString());

    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth").WithTags("Auth").AllowAnonymous();

        auth.MapPost("/login", Login).RequireRateLimiting(LoginRateLimit.Policy);
        auth.MapPost("/refresh", Refresh);
        auth.MapPost("/logout", Logout);
    }

    public static Guid UserId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);

    private static async Task<Results<Ok<SessionResponse>, ProblemHttpResult>> Login(
        LoginRequest request, UserManager<AppUser> users, SessionIssuer sessions, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? string.Empty);
        var password = request.Password ?? string.Empty;

        // Unknown email, wrong password and locked account look the same from outside. Checking a password is slow
        // on purpose, so it always happens: skipping it would tell by the clock which emails have an account.
        var isRight = user is null
            ? users.PasswordHasher.VerifyHashedPassword(Nobody, NobodysPasswordHash, password) != PasswordVerificationResult.Failed
            : await users.CheckPasswordAsync(user, password);

        if (user is null || await users.IsLockedOutAsync(user))
            return Refused();

        if (!isRight)
        {
            await users.AccessFailedAsync(user);
            return Refused();
        }

        await users.ResetAccessFailedCountAsync(user);
        return TypedResults.Ok(await sessions.StartAsync(user, cancellationToken));

        static ProblemHttpResult Refused() =>
            TypedResults.Problem("Email or password is incorrect.", statusCode: StatusCodes.Status401Unauthorized);
    }

    private static async Task<Results<Ok<SessionResponse>, ProblemHttpResult>> Refresh(
        RefreshRequest request, SessionIssuer sessions, CancellationToken cancellationToken)
    {
        var session = await sessions.RefreshAsync(request.RefreshToken ?? string.Empty, cancellationToken);
        return session is null
            ? TypedResults.Problem("Your session has ended. Sign in again.", statusCode: StatusCodes.Status401Unauthorized)
            : TypedResults.Ok(session);
    }

    private static async Task<NoContent> Logout(
        RefreshRequest request, SessionIssuer sessions, CancellationToken cancellationToken)
    {
        await sessions.EndAsync(request.RefreshToken ?? string.Empty, cancellationToken);
        return TypedResults.NoContent();
    }
}
