using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GameStore.Requests;

public class PublisherPayload
{
    [Required]
    [JsonRequired]
    public Guid Id { get; set; }

    [Required]
    public string CompanyName { get; set; } = string.Empty;

    [Required]
    public string HomePage { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;
}