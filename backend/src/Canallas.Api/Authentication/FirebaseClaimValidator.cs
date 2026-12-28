using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Canallas.Api.Authentication;

public static class FirebaseClaimValidator
{
    public static bool ValidateRequiredClaims(TokenValidatedContext context)
    {
        if (!TryReadClaims(context.SecurityToken, out var claims))
        {
            context.Fail("Invalid security token type.");

            return false;
        }

        var sub = claims.FirstOrDefault(claim => claim.Type == "sub")?.Value;

        if (string.IsNullOrWhiteSpace(sub))
        {
            context.Fail("Missing or empty sub claim.");

            return false;
        }

        foreach (var claimName in new[] { "iat", "auth_time" })
        {
            if (!TryReadEpochSeconds(context.SecurityToken, claims, claimName, out var epoch))
            {
                context.Fail($"Claim '{claimName}' is missing or invalid.");

                return false;
            }

            var claimInstant = DateTimeOffset.FromUnixTimeSeconds(epoch);

            if (claimInstant > DateTimeOffset.UtcNow.AddMinutes(1))
            {
                context.Fail($"Claim '{claimName}' is in the future.");

                return false;
            }
        }

        return true;
    }

    private static bool TryReadClaims(object? securityToken, out IReadOnlyList<Claim> claims)
    {
        claims = securityToken switch
        {
            JwtSecurityToken jwt => jwt.Claims.ToArray(),
            JsonWebToken jsonWebToken => jsonWebToken.Claims.ToArray(),
            _ => [],
        };

        return claims.Count > 0 || securityToken is JwtSecurityToken or JsonWebToken;
    }

    private static bool TryReadEpochSeconds(object? securityToken, IReadOnlyList<Claim> claims, string claimName, out long epoch)
    {
        var raw = claims.FirstOrDefault(claim => claim.Type == claimName)?.Value;

        if (TryParseEpochSeconds(raw, out epoch))
        {
            return true;
        }

        if (securityToken is JsonWebToken jsonWebToken)
        {
            if (jsonWebToken.TryGetPayloadValue<long>(claimName, out epoch))
            {
                return true;
            }

            if (jsonWebToken.TryGetPayloadValue<double>(claimName, out var number))
            {
                epoch = (long)number;

                return true;
            }
        }

        epoch = 0;

        return false;
    }

    private static bool TryParseEpochSeconds(string? raw, out long epoch)
    {
        epoch = 0;

        return !string.IsNullOrWhiteSpace(raw)
            && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out epoch);
    }

    public static bool HasAdminClaim(TokenValidatedContext context)
    {
        var admin = context.Principal?.FindFirst("admin")?.Value;

        return string.Equals(admin, "true", StringComparison.OrdinalIgnoreCase);
    }
}