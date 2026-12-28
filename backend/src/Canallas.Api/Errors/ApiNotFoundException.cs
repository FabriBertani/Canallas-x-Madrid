namespace Canallas.Api.Errors;

public sealed class ApiNotFoundException : Exception
{
    public ApiNotFoundException() : base("Resource was not found.")
    {
    }
}