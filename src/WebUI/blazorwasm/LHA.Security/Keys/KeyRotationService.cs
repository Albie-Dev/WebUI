using System.Security.Cryptography;

namespace LHA.Security.Keys;

public record SessionKey(byte[] Key, DateTimeOffset ExpirationTime);

public interface IKeyRotationService
{
    SessionKey GetCurrentKey();
    SessionKey RotateKey();
}

public class KeyRotationService : IKeyRotationService
{
    private SessionKey _currentKey;
    private readonly int _rotationSeconds;
    private readonly TimeProvider _timeProvider;

    public KeyRotationService(TimeProvider timeProvider, int rotationSeconds = 300)
    {
        _rotationSeconds = rotationSeconds;
        _timeProvider = timeProvider;
        _currentKey = GenerateNewKey();
    }

    public SessionKey GetCurrentKey()
    {
        if (_timeProvider.GetUtcNow() >= _currentKey.ExpirationTime)
        {
            return RotateKey();
        }
        return _currentKey;
    }

    public SessionKey RotateKey()
    {
        _currentKey = GenerateNewKey();
        return _currentKey;
    }

    private SessionKey GenerateNewKey()
    {
        var key = new byte[32]; // AES-256
        RandomNumberGenerator.Fill(key);
        return new SessionKey(key, _timeProvider.GetUtcNow().AddSeconds(_rotationSeconds));
    }
}
