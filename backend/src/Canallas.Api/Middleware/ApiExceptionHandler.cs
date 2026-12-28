using Canallas.Api.Errors;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Canallas.Api.Middleware;

public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
  private readonly ILogger<ApiExceptionHandler> _logger = logger;

  public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
  {
    var (statusCode, title) = exception switch
    {
      ApiValidationException => (StatusCodes.Status400BadRequest, "Validation error"),
      ApiNotFoundException => (StatusCodes.Status404NotFound, "Not found"),
      ApiPayloadTooLargeException => (StatusCodes.Status413PayloadTooLarge, "Payload too large"),
      ApiUnsupportedMediaTypeException => (StatusCodes.Status415UnsupportedMediaType, "Unsupported media type"),
      ApiConflictException => (StatusCodes.Status409Conflict, "Conflict"),
      _ => (StatusCodes.Status500InternalServerError, "Unexpected error"),
    };

    if (statusCode >= StatusCodes.Status500InternalServerError)
    {
      _logger.LogError(exception, "Unhandled API exception.");
    }

    var details = new ProblemDetails
    {
      Status = statusCode,
      Title = title,
      Detail = statusCode >= StatusCodes.Status500InternalServerError
        ? "An unexpected error occurred."
        : exception.Message,
      Type = $"https://httpstatuses.com/{statusCode}",
    };

    httpContext.Response.StatusCode = statusCode;

    httpContext.Response.ContentType = "application/problem+json";

    await httpContext.Response.WriteAsJsonAsync(details, cancellationToken);

    return true;
  }
}