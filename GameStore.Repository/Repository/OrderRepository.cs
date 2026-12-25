using GameStore.Repository.Entities;
using GameStore.Repository.Enums;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Repository.Repository;

public class OrderRepository(GameStoreDbContext context) : IOrderRepository
{
    private readonly GameStoreDbContext _context = context;

    public async Task<Order?> GetOpenOrderByCustomerIdAsync(Guid customerId) =>
        await _context.Orders
            .Include(o => o.OrderGames)
            .FirstOrDefaultAsync(o => o.CustomerId == customerId && o.Status == OrderStatus.Open);

    public async Task<Order?> GetByIdAsync(Guid id) =>
        await _context.Orders
            .Include(o => o.OrderGames)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<IEnumerable<Order>> GetCompletedByCustomerIdAsync(Guid customerId) =>
        await _context.Orders
            .Where(o => o.CustomerId == customerId &&
                        (o.Status == OrderStatus.Paid || o.Status == OrderStatus.Cancelled))
            .ToListAsync();

    public async Task AddAsync(Order order) =>
        await _context.Orders.AddAsync(order);

    public Task DeleteAsync(Order order)
    {
        _context.Orders.Remove(order);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyCollection<Order>> GetOrderHistoryAsync(DateTime? startDate, DateTime? endDate)
    {
        var query = _context.Orders.AsQueryable();

        if (startDate.HasValue)
        {
            var start = startDate.Value.Date;
            query = query.Where(o => o.Date >= start);
        }

        if (endDate.HasValue)
        {
            var endExclusive = endDate.Value.Date.AddDays(1);
            query = query.Where(o => o.Date < endExclusive);
        }

        return await query.OrderByDescending(o => o.Date).ToListAsync();
    }

    public async Task<IEnumerable<Order>> GetOrderHistoryByCustomerIdAsync(Guid customerId, DateTime? start, DateTime? end)
    {
        var query = _context.Orders.Where(o => o.CustomerId == customerId);

        if (start.HasValue)
        {
            var startDate = start.Value.Date;
            query = query.Where(o => o.Date >= startDate);
        }

        if (end.HasValue)
        {
            var endExclusive = end.Value.Date.AddDays(1);
            query = query.Where(o => o.Date < endExclusive);
        }

        return await query.OrderByDescending(o => o.Date).ToListAsync();
    }

    public async Task<OrderGame?> GetOrderGameByIdAsync(Guid orderGameId) =>
        await _context.Set<OrderGame>()
            .Include(og => og.Order)
            .FirstOrDefaultAsync(og => og.Id == orderGameId);

    public async Task<OrderGame?> GetOrderGameAsync(Guid orderId, Guid productId) =>
        await _context.Set<OrderGame>()
            .Include(og => og.Order)
            .FirstOrDefaultAsync(og => og.OrderId == orderId && og.ProductId == productId);

    public void RemoveOrderGame(OrderGame orderGame) =>
        _context.Set<OrderGame>().Remove(orderGame);

    public async Task SaveChangesAsync() =>
        await _context.SaveChangesAsync();
}