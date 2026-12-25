using GameStore.Repository.Entities;

namespace GameStore.Repository.Interfaces;

public interface IOrderRepository
{
    Task<Order?> GetOpenOrderByCustomerIdAsync(Guid customerId);

    Task<Order?> GetByIdAsync(Guid id);

    Task<IEnumerable<Order>> GetCompletedByCustomerIdAsync(Guid customerId);

    Task AddAsync(Order order);

    Task DeleteAsync(Order order);

    Task<IReadOnlyCollection<Order>> GetOrderHistoryAsync(DateTime? startDate, DateTime? endDate);

    Task<IEnumerable<Order>> GetOrderHistoryByCustomerIdAsync(Guid customerId, DateTime? start, DateTime? end);

    Task<OrderGame?> GetOrderGameByIdAsync(Guid orderGameId);

    Task<OrderGame?> GetOrderGameAsync(Guid orderId, Guid productId);

    void RemoveOrderGame(OrderGame orderGame);

    Task SaveChangesAsync();
}