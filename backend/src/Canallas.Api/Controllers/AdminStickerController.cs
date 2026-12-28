using Canallas.Api.Authorization;
using Canallas.Api.Contracts;
using Canallas.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Canallas.Api.Controllers;

[ApiController]
[Route("api/admin/stickers")]
[Authorize(Policy = AdminAuthorizationExtensions.AdminOnlyPolicy)]
public sealed class AdminStickerController(StickerModerationService moderationService,
                                           StickerImageQueryService imageQueryService) : ControllerBase
{
    private readonly StickerModerationService _moderationService = moderationService;
    private readonly StickerImageQueryService _imageQueryService = imageQueryService;

    [HttpGet]
    public async Task<ActionResult<AdminStickerListResponse>> List([FromQuery] string status = "pending", [FromQuery] string? cursor = null,
                                                                    CancellationToken cancellationToken = default)
    {
        var parsedStatus = StickerModerationService.ParseQueueStatus(status);

        var response = await _moderationService.GetQueueAsync(parsedStatus, cursor, cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id}/image")]
    public async Task<IActionResult> GetImage(string id, CancellationToken cancellationToken)
    {
        var image = await _imageQueryService.GetAdminInspectableImageAsync(id, cancellationToken);

        Response.Headers.XContentTypeOptions = "nosniff";

        Response.Headers.CacheControl = "no-store";

        HttpContext.Response.OnCompleted(() => image.DisposeAsync().AsTask());

        return File(image.Content, image.ContentType);
    }

    [HttpPost("{id}/approve")]
    public async Task<ActionResult<AdminModerationActionResponse>> Approve(string id, CancellationToken cancellationToken)
    {
        var uid = HttpContext.GetFirebaseUid()
            ?? throw new Errors.ApiValidationException("Administrator identity is missing.");

        var result = await _moderationService.ApproveAsync(id, uid, cancellationToken);

        return StatusCode(result.StatusCode, result.Response);
    }

    [HttpPost("{id}/reject")]
    public async Task<ActionResult<AdminModerationActionResponse>> Reject(string id, CancellationToken cancellationToken)
    {
        var uid = HttpContext.GetFirebaseUid()
            ?? throw new Errors.ApiValidationException("Administrator identity is missing.");

        var result = await _moderationService.RejectAsync(id, uid, cancellationToken);

        return StatusCode(result.StatusCode, result.Response);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var uid = HttpContext.GetFirebaseUid()
            ?? throw new Errors.ApiValidationException("Administrator identity is missing.");

        var result = await _moderationService.DeleteAsync(id, uid, cancellationToken);

        if (result.StatusCode == StatusCodes.Status204NoContent)
        {
            return NoContent();
        }

        return StatusCode(result.StatusCode, result.Response);
    }
}