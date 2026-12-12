using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using LHA.Core.Security;
using LHA.Shared.Contracts;

namespace LHA.Identity.Application;

/// <summary>
/// Generates and validates JWT access tokens and opaque refresh tokens.
/// </summary>
public sealed class JwtTokenService
{
    public const string RefreshTokenProvider = "LHA.Identity";
    public const string RefreshTokenName = "RefreshToken";

    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly JsonWebTokenHandler _handler = new();

    public JwtTokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Generates a signed JWT access token containing user claims.
    /// </summary>
    public string GenerateAccessToken(
        Guid userId,
        string userName,
        string email,
        Guid? tenantId,
        IReadOnlyCollection<string> roles,
        IReadOnlyCollection<string> permissions)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new Dictionary<string, object>
        {
            [LhaClaimTypes.Subject] = userId.ToString(),
            [JwtRegisteredClaimNames.Jti] = Guid.CreateVersion7().ToString(),
            [LhaClaimTypes.PreferredUserName] = userName,
            [LhaClaimTypes.Email] = email,
        };

        if (tenantId.HasValue)
            claims[LhaClaimTypes.TenantId] = tenantId.Value.ToString();

        if (roles.Count > 0)
            claims[LhaClaimTypes.Role] = roles.ToArray();

        if (permissions.Count > 0)
            claims[LhaClaimTypes.Permission] = permissions.ToArray();

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Claims = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(_options.AccessTokenExpirationMinutes),
            SigningCredentials = credentials,
        };

        return _handler.CreateToken(descriptor);
    }

    /// <summary>
    /// Generates a cryptographically-random opaque refresh token.
    /// </summary>
    public static string GenerateRefreshToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    /// <summary>
    /// Returns the expiration time for a new refresh token.
    /// </summary>
    public DateTimeOffset GetRefreshTokenExpiration()
        => _timeProvider.GetUtcNow().AddDays(_options.RefreshTokenExpirationDays);

    /// <summary>
    /// Access token expiration in seconds (used in API responses).
    /// </summary>
    public long AccessTokenExpiresInSeconds
        => _options.AccessTokenExpirationMinutes * 60L;
}
