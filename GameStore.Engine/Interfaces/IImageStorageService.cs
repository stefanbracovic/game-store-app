namespace GameStore.Engine.Interfaces;

public interface IImageStorageService
{
    Task SaveAsync(string dataUri, string blobName, CancellationToken ct = default);

    Task<(byte[] Bytes, string ContentType)?> GetAsync(string blobName, CancellationToken ct = default);

    Task DeleteAsync(string blobName, CancellationToken ct = default);
}
