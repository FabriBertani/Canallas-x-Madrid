using Canallas.Api.Contracts;

namespace Canallas.Api.Services.Interfaces;

public interface IRecaptchaVerifier
{
    Task<RecaptchaVerificationResult> VerifyAsync(string token, string? remoteIp, CancellationToken cancellationToken);
}