using GameStore.Engine.DTO;

namespace GameStore.Requests;

public class UpdatePlatformRequest
{
    public UpdatePlatformDto Platform { get; set; } = null!;
}
