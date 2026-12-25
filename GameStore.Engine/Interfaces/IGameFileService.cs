namespace GameStore.Engine.Interfaces;

public interface IGameFileService
{
    Task<(byte[] Content, string ContentType, string FileName)> GetGameFileByKeyAsync(
        string key,
        CancellationToken ct = default);
}
