using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Canallas.Api.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Canallas.Api.Tests.Authentication;

public class FirebaseClaimValidatorTests
{
    [Fact]
    public void ValidateRequiredClaims_rejects_missing_sub()
    {
        var jwt = new JwtSecurityToken(claims: [new Claim("iat", "1"), new Claim("auth_time", "1")]);
        var context = CreateContext(jwt);
        Assert.False(FirebaseClaimValidator.ValidateRequiredClaims(context));
    }

    [Fact]
    public void ValidateRequiredClaims_rejects_future_iat()
    {
        var future = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
        var jwt = new JwtSecurityToken(claims:
        [
            new Claim("sub", "uid"),
            new Claim("iat", future.ToString()),
            new Claim("auth_time", "1"),
        ]);
        var context = CreateContext(jwt);
        Assert.False(FirebaseClaimValidator.ValidateRequiredClaims(context));
    }

    [Fact]
    public void ValidateRequiredClaims_accepts_json_web_token_used_by_jwt_bearer()
    {
        var issuedAt = DateTimeOffset.UtcNow.AddMinutes(-5).ToUnixTimeSeconds();
        var token = CreateJsonWebToken(new
        {
            sub = "firebase-uid",
            iat = issuedAt,
            auth_time = issuedAt,
            admin = true,
        });

        Assert.True(FirebaseClaimValidator.ValidateRequiredClaims(CreateContext(token)));
    }

    [Fact]
    public void ValidateRequiredClaims_rejects_future_iat_on_json_web_token()
    {
        var future = DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
        var token = CreateJsonWebToken(new
        {
            sub = "firebase-uid",
            iat = future,
            auth_time = future,
        });

        Assert.False(FirebaseClaimValidator.ValidateRequiredClaims(CreateContext(token)));
    }

  [Fact]
  public void Recaptcha_success_does_not_imply_admin_claim()
  {
      var captchaOnlyPrincipal = new ClaimsPrincipal(new ClaimsIdentity());
      Assert.False(FirebaseClaimValidator.HasAdminClaim(new TokenValidatedContext(
          new DefaultHttpContext(),
          new AuthenticationScheme("test", null, typeof(IAuthenticationHandler)),
          new JwtBearerOptions())
      {
          Principal = captchaOnlyPrincipal,
      }));
  }

    private static TokenValidatedContext CreateContext(SecurityToken token)
    {
        var claims = token switch
        {
            JwtSecurityToken jwt => jwt.Claims,
            JsonWebToken jsonWebToken => jsonWebToken.Claims,
            _ => [],
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
        return new TokenValidatedContext(
            new DefaultHttpContext(),
            new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(IAuthenticationHandler)),
            new JwtBearerOptions())
        {
            Principal = principal,
            SecurityToken = token,
        };
    }

    private static JsonWebToken CreateJsonWebToken(object payload)
    {
        var header = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes("""{"alg":"RS256","typ":"JWT"}"""));
        var body = Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)));

        return new JsonWebToken($"{header}.{body}.");
    }
}
