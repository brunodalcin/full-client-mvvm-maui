using System.Threading.RateLimiting;

namespace ClientHub.Api.Auth;

/// <summary>
/// Limits login attempts per address. The account lockout stops many guesses at one account; this stops a few
/// guesses at every account, and keeps the slow password check from being used to exhaust the server.
/// </summary>
public static class LoginRateLimit
{
    public const string Policy = "login";

    private const int DefaultAttemptsPerMinute = 20;

    public static IServiceCollection AddLoginRateLimit(this IServiceCollection services) =>
        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(Policy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = context.RequestServices.GetRequiredService<IConfiguration>()
                        .GetValue("Auth:LoginAttemptsPerMinute", DefaultAttemptsPerMinute),
                    Window = TimeSpan.FromMinutes(1),
                }));
        });
}
