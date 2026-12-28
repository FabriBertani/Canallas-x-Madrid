using System.Buffers.Binary;
using System.Text;
using Canallas.Api.Configuration;
using Canallas.Api.Errors;
using Canallas.Api.Validation;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Tests.Validation;

public class StickerUploadValidatorTests
{
    private static StickerUploadValidator CreateValidator() =>
        new(Options.Create(new UploadOptions
        {
            MaxImageBytes = 5_000_000,
            AllowedContentTypes = ["image/jpeg", "image/png", "image/webp"],
            MaxMultipartRequestBytes = 5_200_000,
        }));

    [Fact]
    public async Task ValidateImageSectionAsync_rejects_empty_stream()
    {
        var validator = CreateValidator();
        await Assert.ThrowsAsync<ApiValidationException>(() =>
            validator.ValidateImageSectionAsync(new MemoryStream(), "image/png", CancellationToken.None));
    }

    [Fact]
    public async Task ValidateImageSectionAsync_accepts_small_png_and_rewinds_stream()
    {
        var validator = CreateValidator();
        var png = CreateSinglePixelPng();
        await using var validated = await validator.ValidateImageSectionAsync(png, "image/png", CancellationToken.None);
        Assert.Equal(0, validated.Stream.Position);
        Assert.Equal(validated.ByteCount, validated.Stream.Length);
        Assert.Equal("image/png", validated.ContentType);
        Assert.Equal("png", validated.FileExtension);
    }

    [Fact]
    public async Task ValidateImageSectionAsync_rejects_png_whose_dimensions_exceed_the_limit()
    {
        var validator = CreateValidator();
        await using var oversized = CreatePngHeader(width: 5000, height: 1);

        var exception = await Assert.ThrowsAsync<ApiValidationException>(() =>
            validator.ValidateImageSectionAsync(oversized, "image/png", CancellationToken.None));

        Assert.Equal("Image exceeds the allowed dimensions.", exception.Message);
    }

    [Theory]
    [InlineData("999", "-3.7")]
    [InlineData("NaN", "0")]
    public void ParseCoordinates_rejects_invalid_values(string lat, string lon)
    {
        Assert.Throws<ApiValidationException>(() => StickerUploadValidator.ParseCoordinates(lat, lon));
    }

    private static MemoryStream CreateSinglePixelPng()
    {
        // 1×1 PNG (valid signature and decodable payload).
        var bytes = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
        return new MemoryStream(bytes);
    }

    private static MemoryStream CreatePngHeader(int width, int height)
    {
        var stream = new MemoryStream();
        stream.Write(Convert.FromHexString("89504E470D0A1A0A"));

        Span<byte> ihdr = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr, width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr[4..], height);
        ihdr[8] = 8;
        ihdr[9] = 2;
        WriteChunk(stream, "IHDR", ihdr);
        WriteChunk(stream, "IEND", []);
        stream.Position = 0;
        return stream;
    }

    private static void WriteChunk(Stream stream, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        stream.Write(length);

        var typeBytes = Encoding.ASCII.GetBytes(type);
        stream.Write(typeBytes);
        stream.Write(data);

        var crcInput = new byte[typeBytes.Length + data.Length];
        typeBytes.CopyTo(crcInput, 0);
        data.CopyTo(crcInput.AsSpan(typeBytes.Length));
        Span<byte> crc = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crc, Crc32(crcInput));
        stream.Write(crc);
    }

    private static uint Crc32(ReadOnlySpan<byte> data)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var value in data)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                var mask = (uint)-(int)(crc & 1);
                crc = (crc >> 1) ^ (0xEDB88320u & mask);
            }
        }

        return ~crc;
    }
}
