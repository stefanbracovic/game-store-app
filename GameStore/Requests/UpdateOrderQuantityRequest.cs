using System.Text.Json.Serialization;

namespace GameStore.Requests;

public class UpdateOrderQuantityRequest
{
    [JsonRequired]
    public int Quantity { get; set; }
}