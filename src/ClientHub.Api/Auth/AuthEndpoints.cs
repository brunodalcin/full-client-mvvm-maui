using System.Security.Claims;
using ClientHub.Api.Data;
using ClientHub.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace ClientHub.Api.Auth;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth").WithTags("Auth").AllowAnonymous();

        auth.MapPost("/login", Login);
        auth.MapPost("/refresh", Refresh);
        auth.MapPost("/logout", Logout);
    }

    public static Guid UserId(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue("sub")!);

    private static async Task<Results<Ok<SessionResponse>, ProblemHttpResult>> Login(
        LoginRequest request, UserManager<AppUser> users, SessionIssuer sessions, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? string.Empty);

        // Unknown email, wrong password and locked account look the same from outside.
        if (user is null || await users.IsLockedOutAsync(user))
            return Refused();

        if (!await users.CheckPasswordAsync(user, request.Password ?? string.Empty))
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
