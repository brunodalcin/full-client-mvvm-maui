using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ClientHub.Api.Auth;

public sealed class JwtOptions
{
    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SigningKey { get; init; } = string.Empty;
    public int AccessTokenMinutes { get; init; }
    public int RefreshTokenDays { get; init; }

    public SymmetricSecurityKey SecurityKey => new(Encoding.UTF8.GetBytes(SigningKey));
}

/// <summary>Stops the API at startup rather than letting it run with a missing or publicly known key.</summary>
public sealed class JwtOptionsValidator(IHostEnvironment environment) : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        if (Encoding.UTF8.GetByteCount(options.SigningKey) < 32)
            return ValidateOptionsResult.Fail("Jwt:SigningKey must be set and have at least 32 bytes.");
        if (!environment.IsDevelopment() && options.SigningKey.StartsWith("development-only", StringComparison.Ordinal))
            return ValidateOptionsResult.Fail("Jwt:SigningKey is the public development key. Set your own.");
        return ValidateOptionsResult.Success;
    }
}
