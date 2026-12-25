namespace GameStore.Engine.Engine;

internal sealed record BoxApiResponse(
    Guid AccountNumber,
    Guid InvoiceNumber,
    int PaymentMethod,
    Guid AccountId,
    decimal Amount);