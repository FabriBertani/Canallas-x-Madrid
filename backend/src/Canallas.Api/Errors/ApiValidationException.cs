namespace Canallas.Api.Errors;

public sealed class ApiValidationException(string message) : Exception(message)
{
}