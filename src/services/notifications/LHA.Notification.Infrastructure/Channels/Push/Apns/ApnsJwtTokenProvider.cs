using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;


namespace LHA.Notification.Infrastructure.Channels.Push.Apns;

public sealed class ApnsJwtTokenProvider
{
    private readonly ApnsProviderSettings _config;
    private readonly TimeProvider _timeProvider;
    private string? _cachedToken;
    private DateTime _tokenExpiry = DateTime.MinValue;

    public ApnsJwtTokenProvider(IOptions<ApnsProviderSettings> config, TimeProvider timeProvider)
    {
        _config = config.Value;
        _timeProvider = timeProvider;
    }

    public string GetToken()
    {
        if (_cachedToken != null && _timeProvider.GetUtcNow().UtcDateTime < _tokenExpiry)
            return _cachedToken;

        // In a real scenario, we'd handle the certificate from settings (e.g. Base64 or File path)
        // Here we assume P8Certificate holds the key content or path
        string p8Content = _config.P8Certificate;
        if (File.Exists(p8Content))
        {
            p8Content = File.ReadAllText(p8Content);
        }

        ECDsa ecdsa = ECDsa.Create();
        ecdsa.ImportFromPem(p8Content);

        var securityKey = new ECDsaSecurityKey(ecdsa) { KeyId = _config.KeyId };
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.EcdsaSha256);

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateJwtSecurityToken(
            issuer: _config.TeamId,
            issuedAt: _timeProvider.GetUtcNow().UtcDateTime,
            signingCredentials: credentials);

        _cachedToken = handler.WriteToken(token);
        _tokenExpiry = _timeProvider.GetUtcNow().UtcDateTime.AddMinutes(50);

        return _cachedToken;
    }
}
