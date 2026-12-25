using System.ComponentModel.DataAnnotations;

namespace GameStore.Requests;

public class UpdatePublisherRequest
{
    [Required]
    public PublisherPayload Publisher { get; set; } = null!;
}