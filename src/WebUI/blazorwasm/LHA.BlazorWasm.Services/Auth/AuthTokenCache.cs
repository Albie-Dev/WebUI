namespace LHA.BlazorWasm.Services.Auth;

/// <summary>
/// Singleton cache for the authentication token to prevent JS interop queues
/// when multiple HTTP requests are made simultaneously.
/// </summary>
public class AuthTokenCache
{
    private readonly TimeProvider _timeProvider;

    public AuthTokenCache(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public DateTimeOffset? ExpirationTime { get; private set; }
    public bool IsInitialized { get; private set; }

    public void SetToken(string? accessToken, string? refreshToken = null, long expiresInSeconds = 0)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        
        if (expiresInSeconds > 0)
        {
            ExpirationTime = _timeProvider.GetUtcNow().AddSeconds(expiresInSeconds);
        }
        else
        {
            ExpirationTime = null;
        }

        IsInitialized = true;
    }

    public void Clear()
    {
        AccessToken = null;
        RefreshToken = null;
        ExpirationTime = null;
        IsInitialized = true;
    }
}
