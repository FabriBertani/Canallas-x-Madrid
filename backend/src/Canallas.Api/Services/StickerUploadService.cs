using Canallas.Api.Configuration;
using Canallas.Api.Contracts;
using Canallas.Api.Domain;
using Canallas.Api.Errors;
using Canallas.Api.Infrastructure.Storage;
using Canallas.Api.Middleware;
using Canallas.Api.Services.Interfaces;
using Canallas.Api.Validation;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Canallas.Api.Services;

public sealed class StickerUploadService(IRecaptchaVerifier recaptchaVerifier,
                                         IStickerRepository repository,
                                         IStickerImageStore imageStore,
                                         StickerUploadValidator validator,
                                         IOptions<UploadOptions> uploadOptions,
                                         ILogger<StickerUploadService> logger)
{
    private static readonly string[] RequiredSectionOrder =
    [
        "recaptchaToken",
        "latitude",
        "longitude",
        "image",
    ];

    private readonly IRecaptchaVerifier _recaptchaVerifier = recaptchaVerifier;
    private readonly IStickerRepository _repository = repository;
    private readonly IStickerImageStore _imageStore = imageStore;
    private readonly StickerUploadValidator _validator = validator;
    private readonly UploadOptions _uploadOptions = uploadOptions.Value;
    private readonly ILogger<StickerUploadService> _logger = logger;

    public async Task<UploadStickerResponse> UploadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var mediaType)
                || !string.Equals(mediaType.MediaType.Value, "multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            throw new ApiValidationException("Content-Type must be multipart/form-data.");
        }

        var boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;

        if (string.IsNullOrWhiteSpace(boundary))
        {
            throw new ApiValidationException("Multipart boundary is missing.");
        }

        var remoteIp = RequestClientIp.GetClientIp(request.HttpContext)?.ToString();

        var reader = new MultipartReader(boundary, request.Body);

        var sectionIndex = 0;

        string? recaptchaToken = null;
        string? latitudeRaw = null;
        string? longitudeRaw = null;

        ValidatedStickerImage? validatedImage = null;

        MultipartSection? section;

        while ((section = await reader.ReadNextSectionAsync(cancellationToken)) is not null)
        {
            if (sectionIndex >= RequiredSectionOrder.Length)
            {
                throw new ApiValidationException("Unexpected multipart section.");
            }

            var expectedName = RequiredSectionOrder[sectionIndex];

            if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var disposition)
                    || !string.Equals(disposition.Name.Value, expectedName, StringComparison.Ordinal))
            {
                throw new ApiValidationException($"Expected multipart section '{expectedName}'.");
            }

            switch (expectedName)
            {
                case "recaptchaToken":
                    recaptchaToken = await ReadSectionAsStringAsync(section, _uploadOptions.MaxRecaptchaTokenBytes, cancellationToken);

                    var verification = await _recaptchaVerifier.VerifyAsync(recaptchaToken, remoteIp, cancellationToken);

                    if (!verification.Success)
                    {
                        throw new ApiValidationException("reCAPTCHA verification failed.");
                    }

                    break;
                case "latitude":
                    latitudeRaw = await ReadSectionAsStringAsync(section, 64, cancellationToken);
                    break;
                case "longitude":
                    longitudeRaw = await ReadSectionAsStringAsync(section, 64, cancellationToken);
                    break;
                case "image":
                    validatedImage = await _validator.ValidateImageSectionAsync(section.Body, section.ContentType, cancellationToken);
                    break;
            }

            sectionIndex++;
        }

        if (sectionIndex != RequiredSectionOrder.Length || validatedImage is null || string.IsNullOrWhiteSpace(recaptchaToken))
        {
            throw new ApiValidationException("Multipart sections are incomplete.");
        }

        var (latitude, longitude) = StickerUploadValidator.ParseCoordinates(latitudeRaw, longitudeRaw);

        var stickerId = Guid.CreateVersion7().ToString("N");

        var objectPath = StickerStorageObjectPaths.Create(stickerId, validatedImage.FileExtension);

        var createdAt = DateTime.UtcNow;

        try
        {
            validatedImage.Stream.Position = 0;

            await _imageStore.UploadAsync(objectPath, validatedImage.Stream, validatedImage.ContentType, cancellationToken);

            var document = StickerDocument.CreatePending(stickerId, latitude, longitude, objectPath, validatedImage.ContentType,
                                                            validatedImage.ByteCount, createdAt);

            await _repository.CreatePendingAsync(document, cancellationToken);
        }
        catch
        {
            try
            {
                await _imageStore.DeleteAsync(objectPath, cancellationToken);
            }
            catch (Exception cleanupException)
            {
                _logger.LogWarning(cleanupException, "Failed to compensate uploaded image for sticker {StickerId}.", stickerId);
            }

            throw;
        }
        finally
        {
            await validatedImage.DisposeAsync();
        }

        return new UploadStickerResponse
        {
            Id = stickerId,
            Status = StickerStatus.Pending.ToFirestoreValue(),
        };
    }

    private static async Task<string> ReadSectionAsStringAsync(MultipartSection section, int maxBytes, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(section.Body);

        var content = await reader.ReadToEndAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ApiValidationException("Multipart text section is empty.");
        }

        if (content.Length > maxBytes)
        {
            throw new ApiPayloadTooLargeException();
        }

        return content;
    }
}