namespace GameStore.Engine.DTO;

public record OrderGameDto(Guid ProductId, decimal Price, int Quantity, int? Discount);