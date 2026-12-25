using GameStore.Engine.DTO;

namespace GameStore.Requests;

public class UpdateGenreRequest
{
    public UpdateGenreDto Genre { get; set; } = null!;
}
