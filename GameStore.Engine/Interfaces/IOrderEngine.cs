using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IOrderEngine
{
    Task AddGameToCartAsync(string gameKey, Guid customerId);

    Task RemoveGameFromCartAsync(string gameKey, Guid customerId);

    Task<IEnumerable<OrderGameDto>> GetCartAsync(Guid customerId);

    Task<IEnumerable<OrderSummaryDto>> GetOrdersAsync(Guid customerId);

    Task<OrderSummaryDto?> GetOrderByIdAsync(Guid id, Guid customerId, bool isPrivileged);

    Task<IEnumerable<OrderGameDto>> GetOrderDetailsAsync(Guid id, Guid customerId, bool isPrivileged);

    Task<PaymentMethodsResponseDto> GetPaymentMethodsAsync();

    Task<IEnumerable<OrderSummaryDto>> GetOrderHistoryAsync(DateTime? start, DateTime? end);

    Task CompleteOrderAsync(Guid orderId);

    Task<bool> ShipOrderAsync(Guid id);

    Task<OrderGameDto?> UpdateOrderDetailQuantityAsync(Guid orderGameId, Guid customerId, int quantity);

    Task<bool> DeleteOrderDetailAsync(Guid orderGameId, Guid customerId);

    Task<OrderGameDto> AddOrderDetailAsync(Guid orderId, string gameKey, Guid customerId);
}