namespace GameStore.Engine.DTO;

public record BoxPaymentResultDto(
    string UserId,
    string OrderId,
    string PaymentDate,
    decimal Sum);