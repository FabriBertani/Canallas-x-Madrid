namespace Canallas.Api.Errors;

public sealed class ApiUnsupportedMediaTypeException(string message) : Exception(message)
{
}