using ClientHub.App.Core.Platform;
using Microsoft.Extensions.Logging;

namespace ClientHub.App.Platform;

public sealed class SecureTokenStore(ILogger<SecureTokenStore> logger) : ITokenStore
{
    private const string Key = "refresh_token";

    public async Task<string?> ReadAsync()
    {
        try
        {
            return await SecureStorage.Default.GetAsync(Key);
        }
        catch (Exception exception)
        {
            // The key store can lose its keys, for example after an app restore. Signing in again fixes it.
            logger.LogWarning(exception, "Could not read the stored session");
            SecureStorage.Default.Remove(Key);
            return null;
        }
    }

    public async Task WriteAsync(string? refreshToken)
    {
        SecureStorage.Default.Remove(Key);
        if (refreshToken is null)
            return;

        try
        {
            await SecureStorage.Default.SetAsync(Key, refreshToken);
        }
        catch (Exception exception)
        {
            // The session still works until the app closes.
            logger.LogWarning(exception, "Could not store the session");
        }
    }
}
