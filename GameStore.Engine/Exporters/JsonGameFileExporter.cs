using System.Text;
using System.Text.Json;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;

namespace GameStore.Engine.Exporters;

public sealed class JsonGameFileExporter(JsonSerializerOptions jsonOptions) : IGameFileExporter
{
    private readonly JsonSerializerOptions _jsonOptions = jsonOptions;

    public string ContentType => "application/json";

    public string FileExtension => "json";

    public byte[] Export(GameDto game)
    {
        var json = JsonSerializer.Serialize(game, _jsonOptions);
        return Encoding.UTF8.GetBytes(json);
    }
}
