using GameStore.Engine.DTO;
using GameStore.Engine.Engine;
using GameStore.Engine.Exceptions;
using GameStore.Repository.Entities;
using GameStore.Repository.Enums;
using GameStore.Repository.Interfaces;
using Microsoft.Extensions.Configuration;
using Moq;
using Xunit;

namespace GameStore.Test;

public class OrderEngineTests
{
    private readonly Mock<IOrderRepository> _orderRepo = new();
    private readonly Mock<IGameRepository> _gameRepo = new();
    private readonly IConfiguration _config;
    private readonly Guid _customerId = Guid.Parse("5aa1c97e-e6b3-497c-8e00-270e96aa0b63");

    public OrderEngineTests()
    {
        var inMemorySettings = new Dictionary<string, string?>
        {
            ["StubCustomerId"] = _customerId.ToString(),
            ["PaymentMethods:Bank:ImageUrl"] = "https://cdn.simpleicons.org/payoneer",
            ["PaymentMethods:Bank:Title"] = "Bank",
            ["PaymentMethods:Bank:Description"] = "Pay via bank invoice PDF.",
            ["PaymentMethods:IBox:ImageUrl"] = "https://cdn.simpleicons.org/mastercard",
            ["PaymentMethods:IBox:Title"] = "IBox terminal",
            ["PaymentMethods:IBox:Description"] = "Pay via IBox terminal.",
            ["PaymentMethods:Visa:ImageUrl"] = "https://cdn.simpleicons.org/visa",
            ["PaymentMethods:Visa:Title"] = "Visa",
            ["PaymentMethods:Visa:Description"] = "Pay with your Visa card.",
        };
        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();
    }

    [Fact]
    public async Task AddGameToCartAsync_GameNotFound_ThrowsNotFoundException()
    {
        _gameRepo.Setup(r => r.GetByKeyAsync("missing")).ReturnsAsync((Game?)null);

        var engine = CreateEngine();

        await Assert.ThrowsAsync<NotFoundException>(() => engine.AddGameToCartAsync("missing", _customerId));
    }

    [Fact]
    public async Task AddGameToCartAsync_OutOfStock_ThrowsValidationDomainException()
    {
        _gameRepo.Setup(r => r.GetByKeyAsync("gta")).ReturnsAsync(new Game { Id = Guid.NewGuid(), UnitInStock = 0 });

        var engine = CreateEngine();

        await Assert.ThrowsAsync<ValidationDomainException>(() => engine.AddGameToCartAsync("gta", _customerId));
    }

    [Fact]
    public async Task AddGameToCartAsync_NoOpenOrder_CreatesOrderAndAddsGame()
    {
        var game = new Game { Id = Guid.NewGuid(), UnitInStock = 5, Price = 10 };
        _gameRepo.Setup(r => r.GetByKeyAsync("gta")).ReturnsAsync(game);
        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(_customerId)).ReturnsAsync((Order?)null);

        var engine = CreateEngine();
        await engine.AddGameToCartAsync("gta", _customerId);

        _orderRepo.Verify(r => r.AddAsync(It.IsAny<Order>()), Times.Once);
        _orderRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task AddGameToCartAsync_ExistingItem_IncrementsQuantity()
    {
        var gameId = Guid.NewGuid();
        var game = new Game { Id = gameId, UnitInStock = 5, Price = 10 };
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = _customerId,
            Status = OrderStatus.Open,
            OrderGames = [new OrderGame { ProductId = gameId, Quantity = 1 }],
        };

        _gameRepo.Setup(r => r.GetByKeyAsync("gta")).ReturnsAsync(game);
        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(_customerId)).ReturnsAsync(order);

        var engine = CreateEngine();
        await engine.AddGameToCartAsync("gta", _customerId);

        Assert.Equal(2, order.OrderGames.First().Quantity);
    }

    [Fact]
    public async Task AddGameToCartAsync_ExceedsStock_ThrowsValidationDomainException()
    {
        var gameId = Guid.NewGuid();
        var game = new Game { Id = gameId, UnitInStock = 1, Price = 10 };
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = _customerId,
            Status = OrderStatus.Open,
            OrderGames = [new OrderGame { ProductId = gameId, Quantity = 1 }],
        };

        _gameRepo.Setup(r => r.GetByKeyAsync("gta")).ReturnsAsync(game);
        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(_customerId)).ReturnsAsync(order);

        var engine = CreateEngine();

        await Assert.ThrowsAsync<ValidationDomainException>(() => engine.AddGameToCartAsync("gta", _customerId));
    }

    [Fact]
    public async Task RemoveGameFromCartAsync_GameNotFound_ThrowsNotFoundException()
    {
        _gameRepo.Setup(r => r.GetByKeyAsync("missing")).ReturnsAsync((Game?)null);

        var engine = CreateEngine();

        await Assert.ThrowsAsync<NotFoundException>(() => engine.RemoveGameFromCartAsync("missing", _customerId));
    }

    [Fact]
    public async Task RemoveGameFromCartAsync_NoOpenOrder_ReturnsWithoutError()
    {
        _gameRepo.Setup(r => r.GetByKeyAsync("gta")).ReturnsAsync(new Game { Id = Guid.NewGuid() });
        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(_customerId)).ReturnsAsync((Order?)null);

        var engine = CreateEngine();
        await engine.RemoveGameFromCartAsync("gta", _customerId);

        _orderRepo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task RemoveGameFromCartAsync_LastItem_DeletesOrder()
    {
        var gameId = Guid.NewGuid();
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = _customerId,
            Status = OrderStatus.Open,
            OrderGames = [new OrderGame { ProductId = gameId, Quantity = 1 }],
        };

        _gameRepo.Setup(r => r.GetByKeyAsync("gta")).ReturnsAsync(new Game { Id = gameId });
        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(_customerId)).ReturnsAsync(order);

        var engine = CreateEngine();
        await engine.RemoveGameFromCartAsync("gta", _customerId);

        _orderRepo.Verify(r => r.DeleteAsync(order), Times.Once);
        _orderRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task GetCartAsync_NoOpenOrder_ReturnsEmpty()
    {
        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(_customerId)).ReturnsAsync((Order?)null);

        var engine = CreateEngine();
        var result = await engine.GetCartAsync(_customerId);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetCartAsync_HasItems_ReturnsDtos()
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = _customerId,
            OrderGames = [new OrderGame { ProductId = Guid.NewGuid(), Price = 10, Quantity = 2, Discount = 0 }],
        };

        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(_customerId)).ReturnsAsync(order);

        var engine = CreateEngine();
        var result = await engine.GetCartAsync(_customerId);

        Assert.Single(result);
    }

    [Fact]
    public async Task GetOrdersAsync_ReturnsOrderSummaries()
    {
        var orders = new List<Order>
        {
            new() { Id = Guid.NewGuid(), CustomerId = _customerId, Date = DateTime.UtcNow },
        };
        _orderRepo.Setup(r => r.GetCompletedByCustomerIdAsync(_customerId)).ReturnsAsync(orders);

        var engine = CreateEngine();
        var result = await engine.GetOrdersAsync(_customerId);

        Assert.Single(result);
    }

    [Fact]
    public async Task GetOrderByIdAsync_OrderExists_ReturnsDto()
    {
        var id = Guid.NewGuid();
        _orderRepo.Setup(r => r.GetByIdAsync(id))
            .ReturnsAsync(new Order { Id = id, CustomerId = _customerId });

        var engine = CreateEngine();
        var result = await engine.GetOrderByIdAsync(id, _customerId, false);

        Assert.NotNull(result);
        Assert.Equal(id, result.Id);
    }

    [Fact]
    public async Task GetOrderByIdAsync_OrderNotFound_ReturnsNull()
    {
        _orderRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Order?)null);

        var engine = CreateEngine();
        var result = await engine.GetOrderByIdAsync(Guid.NewGuid(), _customerId, false);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetOrderDetailsAsync_OrderNotFound_ThrowsNotFoundException()
    {
        _orderRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Order?)null);

        var engine = CreateEngine();

        await Assert.ThrowsAsync<NotFoundException>(() => engine.GetOrderDetailsAsync(Guid.NewGuid(), _customerId, false));
    }

    [Fact]
    public async Task GetOrderDetailsAsync_OrderExists_ReturnsDtos()
    {
        var id = Guid.NewGuid();
        var order = new Order
        {
            Id = id,
            CustomerId = _customerId,
            OrderGames = [new OrderGame { ProductId = Guid.NewGuid(), Price = 20, Quantity = 1, Discount = 0 }],
        };
        _orderRepo.Setup(r => r.GetByIdAsync(id)).ReturnsAsync(order);

        var engine = CreateEngine();
        var result = await engine.GetOrderDetailsAsync(id, _customerId, false);

        Assert.Single(result);
    }

    [Fact]
    public async Task GetPaymentMethodsAsync_ReturnsThreeMethods()
    {
        var engine = CreateEngine();
        var result = await engine.GetPaymentMethodsAsync();

        Assert.Equal(3, result.PaymentMethods.Count());
    }

    [Fact]
    public async Task GetPaymentMethodsAsync_ReturnsCorrectTitles()
    {
        var engine = CreateEngine();
        var result = await engine.GetPaymentMethodsAsync();
        var titles = result.PaymentMethods.Select(m => m.Title).ToList();

        Assert.Contains("Bank", titles);
        Assert.Contains("IBox terminal", titles);
        Assert.Contains("Visa", titles);
    }

    [Fact]
    public async Task CompleteOrderAsync_OrderNotFound_ThrowsNotFoundException()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var gameRepo = new Mock<IGameRepository>();
        var config = BuildConfig();

        orderRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Order?)null);

        var engine = new OrderEngine(orderRepo.Object, gameRepo.Object, config);

        await Assert.ThrowsAsync<NotFoundException>(() => engine.CompleteOrderAsync(Guid.NewGuid()));
    }

    private static IConfiguration BuildConfig()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["StubCustomerId"] = Guid.NewGuid().ToString(),
                ["PaymentMethods:Bank:ImageUrl"] = "bank.png",
                ["PaymentMethods:Bank:Title"] = "Bank",
                ["PaymentMethods:Bank:Description"] = "Bank desc",
                ["PaymentMethods:IBox:ImageUrl"] = "ibox.png",
                ["PaymentMethods:IBox:Title"] = "IBox",
                ["PaymentMethods:IBox:Description"] = "IBox desc",
                ["PaymentMethods:Visa:ImageUrl"] = "visa.png",
                ["PaymentMethods:Visa:Title"] = "Visa",
                ["PaymentMethods:Visa:Description"] = "Visa desc",
            })
            .Build();
    }

    [Fact]
    public async Task CompleteOrderAsync_OrderNotOpen_ThrowsValidationDomainException()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var gameRepo = new Mock<IGameRepository>();
        var config = BuildConfig();

        var order = new Order
        {
            Id = Guid.NewGuid(),
            Status = OrderStatus.Paid,
            OrderGames = [],
        };

        orderRepo.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);

        var engine = new OrderEngine(orderRepo.Object, gameRepo.Object, config);

        await Assert.ThrowsAsync<ValidationDomainException>(() => engine.CompleteOrderAsync(order.Id));
    }

    [Fact]
    public async Task CompleteOrderAsync_NotEnoughStock_ThrowsValidationDomainException()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var gameRepo = new Mock<IGameRepository>();
        var config = BuildConfig();

        var gameId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        var order = new Order
        {
            Id = orderId,
            Status = OrderStatus.Open,
            OrderGames =
            [
                new OrderGame { ProductId = gameId, Quantity = 3, Price = 10 },
            ],
        };

        var game = new Game
        {
            Id = gameId,
            Name = "FIFA",
            UnitInStock = 1,
        };

        orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        gameRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

        var engine = new OrderEngine(orderRepo.Object, gameRepo.Object, config);

        await Assert.ThrowsAsync<ValidationDomainException>(() => engine.CompleteOrderAsync(orderId));
    }

    [Fact]
    public async Task CompleteOrderAsync_ValidOrder_UpdatesStockAndMarksPaid()
    {
        var orderRepo = new Mock<IOrderRepository>();
        var gameRepo = new Mock<IGameRepository>();
        var config = BuildConfig();

        var gameId = Guid.NewGuid();
        var order = new Order
        {
            Id = Guid.NewGuid(),
            Status = OrderStatus.Open,
            OrderGames =
            [
                new OrderGame { ProductId = gameId, Quantity = 2, Price = 10 }
            ],
        };

        var game = new Game
        {
            Id = gameId,
            Name = "FIFA",
            UnitInStock = 5,
        };

        orderRepo.Setup(r => r.GetByIdAsync(order.Id)).ReturnsAsync(order);
        gameRepo.Setup(r => r.GetByIdAsync(gameId)).ReturnsAsync(game);

        var engine = new OrderEngine(orderRepo.Object, gameRepo.Object, config);

        await engine.CompleteOrderAsync(order.Id);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(3, game.UnitInStock);
        orderRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    private OrderEngine CreateEngine() =>
        new(_orderRepo.Object, _gameRepo.Object, _config);
}