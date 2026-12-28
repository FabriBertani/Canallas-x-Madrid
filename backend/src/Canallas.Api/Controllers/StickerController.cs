using Canallas.Api.Contracts;
using Canallas.Api.Middleware;
using Canallas.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Canallas.Api.Controllers;

[ApiController]
[Route("api/stickers")]
[AllowAnonymous]
public sealed class StickerController(StickerQueryService queryService,
                                      StickerImageQueryService imageQueryService,
                                      StickerUploadService uploadService) : ControllerBase
{
    private readonly StickerQueryService _queryService = queryService;
    private readonly StickerImageQueryService _imageQueryService = imageQueryService;
    private readonly StickerUploadService _uploadService = uploadService;

    [HttpGet]
    public async Task<ActionResult<StickerMapResponse>> GetMap([FromQuery] double west, [FromQuery] double south,
                                                                [FromQuery] double east, [FromQuery] double north,
                                                                [FromQuery] string? cursor, CancellationToken cancellationToken)
    {
        var response = await _queryService.GetApprovedInBoundsAsync(west, south, east, north, cursor, cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id}/image")]
    public async Task<IActionResult> GetImage(string id, CancellationToken cancellationToken)
    {
        var image = await _imageQueryService.GetApprovedImageAsync(id, cancellationToken);

        Response.Headers.XContentTypeOptions = "nosniff";

        Response.Headers.CacheControl = "no-store";

        HttpContext.Response.OnCompleted(() => image.DisposeAsync().AsTask());

        return File(image.Content, image.ContentType);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [DisableFormValueModelBinding]
    [EnableRateLimiting(RateLimitingExtensions.UploadPolicyName)]
    public async Task<ActionResult<UploadStickerResponse>> Upload(CancellationToken cancellationToken)
    {
        var response = await _uploadService.UploadAsync(Request, cancellationToken);

        return Accepted(response);
    }
}