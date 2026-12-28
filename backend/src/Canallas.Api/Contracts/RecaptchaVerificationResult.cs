namespace Canallas.Api.Contracts;

public sealed class RecaptchaVerificationResult
{
    public required bool Success { get; init; }

    public string? FailureCode { get; init; }

    public static RecaptchaVerificationResult Succeeded() => new() { Success = true };

    public static RecaptchaVerificationResult Failed(string failureCode) =>
        new() { Success = false, FailureCode = failureCode };
}