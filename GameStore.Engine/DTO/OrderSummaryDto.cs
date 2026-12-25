namespace GameStore.Engine.DTO;

public record OrderSummaryDto(Guid Id, Guid CustomerId, DateTime? Date);