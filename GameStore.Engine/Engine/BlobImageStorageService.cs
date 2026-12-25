using System.ComponentModel.DataAnnotations;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using GameStore.Engine.Interfaces;
using Microsoft.Extensions.Options;

namespace GameStore.Engine.Engine;

public class BlobImageStorageService(IOptions<BlobStorageOptions> options) : IImageStorageService
{
    private static readonly string[] AllowedTypes =
    [
        "image/png",
        "image/jpeg",
        "image/gif",
        "image/webp",
    ];

    private readonly BlobContainerClient _container = new(
            options.Value.ConnectionString,
            options.Value.ContainerName);

    public async Task SaveAsync(string dataUri, string blobName, CancellationToken ct = default)
    {
        var (contentType, bytes) = ParseDataUri(dataUri);

        await _container.CreateIfNotExistsAsync(cancellationToken: ct);

        using var stream = new MemoryStream(bytes);
        var uploadOptions = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
        };

        await _container.GetBlobClient(blobName).UploadAsync(stream, uploadOptions, ct);
    }

    public async Task<(byte[] Bytes, string ContentType)?> GetAsync(
        string blobName,
        CancellationToken ct = default)
    {
        var blob = _container.GetBlobClient(blobName);

        if (!await blob.ExistsAsync(ct))
        {
            return null;
        }

        var result = await blob.DownloadContentAsync(ct);
        return (result.Value.Content.ToArray(), result.Value.Details.ContentType);
    }

    public async Task DeleteAsync(string blobName, CancellationToken ct = default)
    {
        await _container.CreateIfNotExistsAsync(cancellationToken: ct);
        await _container.DeleteBlobIfExistsAsync(blobName, cancellationToken: ct);
    }

    private static (string ContentType, byte[] Bytes) ParseDataUri(string dataUri)
    {
        var commaIndex = dataUri.IndexOf(',', StringComparison.Ordinal);

        if (!dataUri.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || commaIndex < 0)
        {
            throw new ValidationException("Invalid image format.");
        }

        var meta = dataUri[5..commaIndex];
        var contentType = meta.Split(';')[0].ToLowerInvariant();

        if (!AllowedTypes.Contains(contentType))
        {
            throw new ValidationException("Unsupported image type.");
        }

        try
        {
            var bytes = Convert.FromBase64String(dataUri[(commaIndex + 1)..]);
            return (contentType, bytes);
        }
        catch (FormatException)
        {
            throw new ValidationException("Image is not valid base64.");
        }
    }
}