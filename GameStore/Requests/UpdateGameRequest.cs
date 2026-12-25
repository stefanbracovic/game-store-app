using System.Text.Json.Serialization;
using GameStore.Engine.DTO;

namespace GameStore.Requests;

public class UpdateGameRequest
{
    public UpdateGameBodyDto Game { get; set; } = null!;

    public string? Image { get; set; }

    public List<Guid> Genres { get; set; } = [];

    public List<Guid> Platforms { get; set; } = [];

    [JsonRequired]
    public Guid Publisher { get; set; }
}
