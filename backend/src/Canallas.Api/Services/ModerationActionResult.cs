using Canallas.Api.Contracts;

namespace Canallas.Api.Services;

public sealed class ModerationActionResult
{
    public required int StatusCode { get; init; }

    public AdminModerationActionResponse? Response { get; init; }
}