using Canallas.Api.Configuration;
using Canallas.Api.Errors;
using Microsoft.Extensions.Options;
using OneImage;

namespace Canallas.Api.Validation;

public sealed class StickerUploadValidator(IOptions<UploadOptions> options)
{
    private readonly UploadOptions _options = options.Value;

    public static (double Latitude, double Longitude) ParseCoordinates(string? latitudeRaw, string? longitudeRaw)
    {
        if (!double.TryParse(latitudeRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var latitude) ||
            !double.TryParse(longitudeRaw, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var longitude))
        {
            throw new ApiValidationException("Latitude and longitude must be valid decimal numbers.");
        }

        if (double.IsNaN(latitude) || double.IsInfinity(latitude) ||
            double.IsNaN(longitude) || double.IsInfinity(longitude))
        {
            throw new ApiValidationException("Coordinates must be finite.");
        }

        if (latitude is < -90 or > 90)
        {
            throw new ApiValidationException("Latitude must be between -90 and 90.");
        }

        if (longitude is < -180 or > 180)
        {
            throw new ApiValidationException("Longitude must be between -180 and 180.");
        }

        return (latitude, longitude);
    }

    public async Task<ValidatedStickerImage> ValidateImageSectionAsync(Stream source, string? declaredContentType, CancellationToken cancellationToken)
    {
        await using var bounded = await CopyWithLimitAsync(source, _options.MaxImageBytes, cancellationToken);

        if (bounded.Length == 0)
        {
            throw new ApiValidationException("Image file is empty.");
        }

        if (bounded.Length >= _options.MaxImageBytes)
        {
            throw new ApiPayloadTooLargeException();
        }

        var detectedMime = DetectMimeType(bounded);

        var normalizedDeclared = NormalizeMime(declaredContentType);

        if (!_options.AllowedContentTypes.Contains(detectedMime, StringComparer.OrdinalIgnoreCase))
        {
            throw new ApiUnsupportedMediaTypeException("Unsupported image format.");
        }

        if (!string.IsNullOrWhiteSpace(normalizedDeclared) &&
            !string.Equals(normalizedDeclared, detectedMime, StringComparison.OrdinalIgnoreCase))
        {
            throw new ApiUnsupportedMediaTypeException("Image content does not match the declared MIME type.");
        }

        bounded.Position = 0;

        var sanitized = new MemoryStream();
        var extension = MimeToExtension(detectedMime);

        try
        {
            await Task.Run(
                () => SanitizeAndEncode(bounded, detectedMime, sanitized, cancellationToken),
                cancellationToken);
        }
        catch (ImageLimitException)
        {
            throw new ApiValidationException("Image exceeds the allowed dimensions.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is not ApiValidationException and not ApiUnsupportedMediaTypeException)
        {
            throw new ApiValidationException("Image is truncated or malformed.");
        }

        sanitized.Position = 0;

        return new ValidatedStickerImage
        {
            Stream = sanitized,
            ContentType = detectedMime,
            FileExtension = extension,
            ByteCount = sanitized.Length,
        };
    }

    private static void SanitizeAndEncode(
        Stream input,
        string detectedMime,
        Stream output,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var limits = StickerImageLimits();
        var image = Image.Load(input, new LoadOptions { Limits = limits, Validate = true }, cancellationToken);
        var stripped = image.StripMetadata();

        switch (detectedMime)
        {
            case "image/jpeg":
                stripped.Save(
                    output,
                    JpegFormat.Instance,
                    new SaveOptions
                    {
                        Limits = limits,
                        EncoderOptions = new JpegEncoderOptions { Quality = 90 },
                    },
                    cancellationToken);
                break;
            case "image/png":
                stripped.Save(output, PngFormat.Instance, new SaveOptions { Limits = limits }, cancellationToken);
                break;
            case "image/webp":
                stripped.Save(
                    output,
                    WebPFormat.Instance,
                    new SaveOptions
                    {
                        Limits = limits,
                        EncoderOptions = new WebPEncoderOptions { Quality = 90 },
                    },
                    cancellationToken);
                break;
            default:
                throw new ApiUnsupportedMediaTypeException("Unsupported image format.");
        }
    }

    private static ImageLimits StickerImageLimits() => new()
    {
        MaxDimension = 4096,
        MaxPixelsPerFrame = 16_000_000,
        MaxFrames = 1,
    };

    private static async Task<MemoryStream> CopyWithLimitAsync(Stream source, int maxBytes, CancellationToken cancellationToken)
    {
        var buffer = new MemoryStream();

        var chunk = new byte[81920];

        var total = 0L;

        while (true)
        {
            var read = await source.ReadAsync(chunk.AsMemory(0, chunk.Length), cancellationToken);

            if (read == 0)
            {
                break;
            }

            total += read;

            if (total >= maxBytes)
            {
                throw new ApiPayloadTooLargeException();
            }

            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        buffer.Position = 0;

        return buffer;
    }

    private static string DetectMimeType(Stream stream)
    {
        Span<byte> header = stackalloc byte[12];

        stream.Position = 0;

        var read = stream.Read(header);

        stream.Position = 0;

        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return "image/jpeg";
        }

        if (read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
        {
            return "image/png";
        }

        if (read >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
        {
            return "image/webp";
        }

        throw new ApiUnsupportedMediaTypeException("Unsupported image signature.");
    }

    private static string? NormalizeMime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Split(';', 2)[0].Trim().ToLowerInvariant();

        return normalized;
    }

    private static string MimeToExtension(string mime) =>
        mime switch
        {
            "image/jpeg" => "jpg",
            "image/png" => "png",
            "image/webp" => "webp",
            _ => throw new ApiUnsupportedMediaTypeException("Unsupported image format."),
        };
}
