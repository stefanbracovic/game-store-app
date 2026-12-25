using GameStore.Engine.Interfaces;

namespace GameStore.Engine.Engine;

public sealed class DownloadGameFile(
    IGameEngine gameEngine,
    IGameFileExporter exporter)
    : IGameFileService
{
    private readonly IGameEngine _gameEngine = gameEngine;
    private readonly IGameFileExporter _exporter = exporter;

    public async Task<(byte[] Content, string ContentType, string FileName)> GetGameFileByKeyAsync(
        string key,
        CancellationToken ct = default)
    {
        var game = await _gameEngine.GetByKeyAsync(key) ?? throw new KeyNotFoundException($"Game with key '{key}' not found.");
        var bytes = _exporter.Export(game);
        var fileName = $"{key}.{_exporter.FileExtension}";

        return (bytes, _exporter.ContentType, fileName);
    }
}
