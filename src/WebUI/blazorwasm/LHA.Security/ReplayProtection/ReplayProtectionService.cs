namespace LHA.Security.ReplayProtection;

public interface INonceStore
{
    Task<bool> TryAddAsync(string nonce, TimeSpan expiry);
}

public class ReplayProtectionService
{
    private readonly INonceStore _nonceStore;
    private readonly int _maxRequestAgeSeconds;
    private readonly TimeProvider _timeProvider;

    public ReplayProtectionService(
        INonceStore nonceStore,
        TimeProvider timeProvider,
        int maxRequestAgeSeconds = 30)
    {
        _nonceStore = nonceStore;
        _timeProvider = timeProvider;
        _maxRequestAgeSeconds = maxRequestAgeSeconds;
    }

    public async Task<bool> IsValidAsync(string nonce, string timestampStr)
    {
        if (!long.TryParse(timestampStr, out var timestamp)) return false;

        var requestTime = DateTimeOffset.FromUnixTimeSeconds(timestamp);
        var now = _timeProvider.GetUtcNow();

        // Check if timestamp is too old or in the future
        if (Math.Abs((now - requestTime).TotalSeconds) > _maxRequestAgeSeconds)
        {
            return false;
        }

        // Try to add nonce to store (fails if exists)
        return await _nonceStore.TryAddAsync(nonce, TimeSpan.FromSeconds(_maxRequestAgeSeconds * 2));
    }
}
