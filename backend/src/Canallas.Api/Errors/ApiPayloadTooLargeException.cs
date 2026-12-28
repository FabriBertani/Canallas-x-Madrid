namespace Canallas.Api.Errors;

public sealed class ApiPayloadTooLargeException : Exception
{
    public ApiPayloadTooLargeException() : base("The request payload is too large.")
    {
    }
}