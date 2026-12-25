using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IPaymentMicroserviceClient
{
    Task<BoxPaymentResultDto> PayByIBoxAsync(Guid userId, Guid orderId, decimal sum);

    Task PayByVisaAsync(Guid userId, Guid orderId, decimal sum, VisaModel card);
}
