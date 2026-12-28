namespace Canallas.Api.Errors;

public sealed class ApiConflictException : Exception
{
    public ApiConflictException() : base("The requested state transition is not allowed.")
    {
    }
}