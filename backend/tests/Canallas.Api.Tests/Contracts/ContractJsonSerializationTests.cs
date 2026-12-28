using System.Text.Json;
using System.Text.Json.Serialization;
using Canallas.Api.Contracts;
using Canallas.Api.Domain;

namespace Canallas.Api.Tests.Contracts;

public class ContractJsonSerializationTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    [Fact]
    public void StickerMapItemResponse_uses_public_fields_only()
    {
        var json = JsonSerializer.Serialize(
            new StickerMapItemResponse
            {
                Id = "sticker-1",
                Latitude = 40.4,
                Longitude = -3.7,
                ImagePath = "/api/stickers/sticker-1/image",
                CreatedAtUtc = new DateTime(2026, 11, 7, 12, 0, 0, DateTimeKind.Utc),
            },
            Options);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.True(root.TryGetProperty("id", out _));
        Assert.True(root.TryGetProperty("imagePath", out _));
        Assert.False(root.TryGetProperty("storageObjectPath", out _));
        Assert.Equal("/api/stickers/sticker-1/image", root.GetProperty("imagePath").GetString());
    }

    [Fact]
    public void AdminStickerResponse_omits_storage_paths()
    {
        var json = JsonSerializer.Serialize(
            new AdminStickerResponse
            {
                Id = "sticker-1",
                Latitude = 40.4,
                Longitude = -3.7,
                Status = StickerStatus.Pending.ToFirestoreValue(),
                CreatedAtUtc = new DateTime(2026, 11, 7, 12, 0, 0, DateTimeKind.Utc),
                ImageAvailable = true,
                ImagePath = "/api/admin/stickers/sticker-1/image",
            },
            Options);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.True(root.TryGetProperty("imageAvailable", out _));
        Assert.False(root.TryGetProperty("storageObjectPath", out _));
    }

    [Fact]
    public void UploadStickerResponse_serializes_pending_status()
    {
        var json = JsonSerializer.Serialize(
            new UploadStickerResponse { Id = "abc", Status = "pending" },
            Options);

        Assert.Contains("\"status\":\"pending\"", json.Replace(" ", string.Empty));
    }

    [Fact]
    public void Http_dtos_do_not_expose_storage_object_path()
    {
        Assert.Null(typeof(StickerMapItemResponse).GetProperty("StorageObjectPath"));
        Assert.Null(typeof(AdminStickerResponse).GetProperty("StorageObjectPath"));
        Assert.Null(typeof(UploadStickerResponse).GetProperty("StorageObjectPath"));
        Assert.NotNull(typeof(StickerDocument).GetProperty("StorageObjectPath"));
    }
}
