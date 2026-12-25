using System.ComponentModel.DataAnnotations;

namespace GameStore.Requests;

public class CreateGenreRequest
{
    [Required]
    public GenrePayload Genre { get; set; } = null!;
}
