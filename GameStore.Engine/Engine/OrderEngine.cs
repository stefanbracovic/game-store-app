using GameStore.Engine.DTO;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository.Entities;
using GameStore.Repository.Enums;
using GameStore.Repository.Interfaces;
using Microsoft.Extensions.Configuration;

namespace GameStore.Engine.Engine;

public class OrderEngine(
    IOrderRepository orderRepository,
    IGameRepository gameRepository,
    IConfiguration config) : IOrderEngine
{
    private const string OrderNotFoundMessage = "Order not found.";
    private const string OrderDetailNotFoundMessage = "Order detail not found.";

    private readonly IOrderRepository _orderRepository = orderRepository;
    private readonly IGameRepository _gameRepository = gameRepository;
    private readonly IConfiguration _config = config;

    public async Task AddGameToCartAsync(string gameKey, Guid customerId)
    {
        var game = await _gameRepository.GetByKeyAsync(gameKey)
            ?? throw new NotFoundException($"Game '{gameKey}' not found.");

        if (game.UnitInStock <= 0)
        {
            throw new ValidationDomainException("Game is out of stock.");
        }

        var openOrder = await _orderRepository.GetOpenOrderByCustomerIdAsync(customerId);

        if (openOrder is null)
        {
            openOrder = new Order { Id = Guid.NewGuid(), CustomerId = customerId, Status = OrderStatus.Open };
            await _orderRepository.AddAsync(openOrder);
        }

        var existing = openOrder.OrderGames.FirstOrDefault(og => og.ProductId == game.Id);
        if (existing is not null)
        {
            if (existing.Quantity + 1 > game.UnitInStock)
            {
                throw new ValidationDomainException("Cannot exceed available stock.");
            }

            existing.Quantity++;
        }
        else
        {
            openOrder.OrderGames.Add(new OrderGame
            {
                Id = Guid.NewGuid(),
                OrderId = openOrder.Id,
                ProductId = game.Id,
                Price = game.Price,
                Quantity = 1,
                Discount = game.Discount,
            });
        }

        await _orderRepository.SaveChangesAsync();
    }

    public async Task RemoveGameFromCartAsync(string gameKey, Guid customerId)
    {
        var game = await _gameRepository.GetByKeyAsync(gameKey)
            ?? throw new NotFoundException($"Game '{gameKey}' not found.");

        var openOrder = await _orderRepository.GetOpenOrderByCustomerIdAsync(customerId);
        if (openOrder is null)
        {
            return;
        }

        var item = openOrder.OrderGames.FirstOrDefault(og => og.ProductId == game.Id);
        if (item is null)
        {
            return;
        }

        openOrder.OrderGames.Remove(item);

        if (openOrder.OrderGames.Count == 0)
        {
            await _orderRepository.DeleteAsync(openOrder);
        }

        await _orderRepository.SaveChangesAsync();
    }

    public async Task<IEnumerable<OrderGameDto>> GetCartAsync(Guid customerId)
    {
        var order = await _orderRepository.GetOpenOrderByCustomerIdAsync(customerId);
        return order?.OrderGames.Select(og => new OrderGameDto(og.ProductId, og.Price, og.Quantity, og.Discount))
            ?? [];
    }

    public async Task<IEnumerable<OrderSummaryDto>> GetOrdersAsync(Guid customerId)
    {
        var orders = await _orderRepository.GetCompletedByCustomerIdAsync(customerId);
        return orders.Select(o => new OrderSummaryDto(o.Id, o.CustomerId, o.Date));
    }

    public async Task<OrderSummaryDto?> GetOrderByIdAsync(Guid id, Guid customerId, bool isPrivileged)
    {
        var order = await _orderRepository.GetByIdAsync(id);

        return order is null || (!isPrivileged && order.CustomerId != customerId)
            ? null
            : new OrderSummaryDto(order.Id, order.CustomerId, order.Date);
    }

    public async Task<IEnumerable<OrderGameDto>> GetOrderDetailsAsync(Guid id, Guid customerId, bool isPrivileged)
    {
        var order = await _orderRepository.GetByIdAsync(id);

        return order is null || (!isPrivileged && order.CustomerId != customerId)
            ? throw new NotFoundException(OrderNotFoundMessage)
            : order.OrderGames.Select(og => new OrderGameDto(og.ProductId, og.Price, og.Quantity, og.Discount));
    }

    public Task<PaymentMethodsResponseDto> GetPaymentMethodsAsync()
    {
        var methods = new[]
        {
            new PaymentMethodDto(
                _config["PaymentMethods:Bank:ImageUrl"]!,
                _config["PaymentMethods:Bank:Title"]!,
                _config["PaymentMethods:Bank:Description"]!),
            new PaymentMethodDto(
                _config["PaymentMethods:IBox:ImageUrl"]!,
                _config["PaymentMethods:IBox:Title"]!,
                _config["PaymentMethods:IBox:Description"]!),
            new PaymentMethodDto(
                _config["PaymentMethods:Visa:ImageUrl"]!,
                _config["PaymentMethods:Visa:Title"]!,
                _config["PaymentMethods:Visa:Description"]!),
        };
        return Task.FromResult(new PaymentMethodsResponseDto(methods));
    }

    public async Task<IEnumerable<OrderSummaryDto>> GetOrderHistoryAsync(DateTime? start, DateTime? end)
    {
        var orders = await _orderRepository.GetOrderHistoryAsync(start, end);
        return orders.Select(o => new OrderSummaryDto(o.Id, o.CustomerId, o.Date));
    }

    public async Task CompleteOrderAsync(Guid orderId)
    {
        var openOrder = await _orderRepository.GetByIdAsync(orderId)
            ?? throw new NotFoundException(OrderNotFoundMessage);

        if (openOrder.Status != OrderStatus.Open)
        {
            throw new ValidationDomainException("Order is not open.");
        }

        foreach (var item in openOrder.OrderGames)
        {
            var game = await _gameRepository.GetByIdAsync(item.ProductId)
                ?? throw new NotFoundException($"Game '{item.ProductId}' no longer exists.");

            if (game.UnitInStock < item.Quantity)
            {
                throw new ValidationDomainException(
                    $"'{game.Name}' no longer has enough stock. Available: {game.UnitInStock}, requested: {item.Quantity}.");
            }
        }

        foreach (var item in openOrder.OrderGames)
        {
            var game = await _gameRepository.GetByIdAsync(item.ProductId);
            game!.UnitInStock -= item.Quantity;
        }

        openOrder.Status = OrderStatus.Paid;
        openOrder.Date = DateTime.UtcNow;

        await _orderRepository.SaveChangesAsync();
    }

    public async Task<bool> ShipOrderAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order is null)
        {
            return false;
        }

        order.Status = OrderStatus.Shipped;
        await _orderRepository.SaveChangesAsync();
        return true;
    }

    public async Task<OrderGameDto?> UpdateOrderDetailQuantityAsync(Guid orderGameId, Guid customerId, int quantity)
    {
        if (quantity <= 0)
        {
            throw new ValidationDomainException("Quantity must be greater than zero.");
        }

        var orderGame = await _orderRepository.GetOrderGameByIdAsync(orderGameId);

        if (orderGame is null || orderGame.Order.CustomerId != customerId)
        {
            throw new NotFoundException(OrderDetailNotFoundMessage);
        }

        if (orderGame.Order.Status != OrderStatus.Open)
        {
            throw new ValidationDomainException("Only open orders can be modified.");
        }

        var game = await _gameRepository.GetByIdAsync(orderGame.ProductId)
            ?? throw new NotFoundException("Game no longer exists.");

        if (quantity > game.UnitInStock)
        {
            throw new ValidationDomainException("Cannot exceed available stock.");
        }

        orderGame.Quantity = quantity;
        await _orderRepository.SaveChangesAsync();

        return new OrderGameDto(orderGame.ProductId, orderGame.Price, orderGame.Quantity, orderGame.Discount);
    }

    public async Task<bool> DeleteOrderDetailAsync(Guid orderGameId, Guid customerId)
    {
        var orderGame = await _orderRepository.GetOrderGameByIdAsync(orderGameId);

        if (orderGame is null || orderGame.Order.CustomerId != customerId)
        {
            return false;
        }

        if (orderGame.Order.Status != OrderStatus.Open)
        {
            throw new ValidationDomainException("Only open orders can be modified.");
        }

        _orderRepository.RemoveOrderGame(orderGame);
        await _orderRepository.SaveChangesAsync();
        return true;
    }

    public async Task<OrderGameDto> AddOrderDetailAsync(Guid orderId, string gameKey, Guid customerId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId);

        if (order is null || order.CustomerId != customerId)
        {
            throw new NotFoundException(OrderNotFoundMessage);
        }

        if (order.Status != OrderStatus.Open)
        {
            throw new ValidationDomainException("Only open orders can be modified.");
        }

        var game = await _gameRepository.GetByKeyAsync(gameKey)
            ?? throw new NotFoundException($"Game '{gameKey}' not found.");

        if (game.UnitInStock <= 0)
        {
            throw new ValidationDomainException("Game is out of stock.");
        }

        var existing = await _orderRepository.GetOrderGameAsync(orderId, game.Id);
        if (existing is not null)
        {
            if (existing.Quantity + 1 > game.UnitInStock)
            {
                throw new ValidationDomainException("Cannot exceed available stock.");
            }

            existing.Quantity++;
            await _orderRepository.SaveChangesAsync();
            return new OrderGameDto(existing.ProductId, existing.Price, existing.Quantity, existing.Discount);
        }

        var orderGame = new OrderGame
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            ProductId = game.Id,
            Price = game.Price,
            Quantity = 1,
            Discount = game.Discount,
        };

        order.OrderGames.Add(orderGame);
        await _orderRepository.SaveChangesAsync();

        return new OrderGameDto(orderGame.ProductId, orderGame.Price, orderGame.Quantity, orderGame.Discount);
    }
}