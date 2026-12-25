using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IPaymentEngine
{
    Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request);
}