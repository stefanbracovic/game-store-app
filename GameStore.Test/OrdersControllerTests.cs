using System.Security.Claims;
using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class OrdersControllerTests
{
    private readonly Mock<IOrderEngine> _mockEngine = new();

    [Fact]
    public async Task RemoveFromCart_ReturnsOk()
    {
        _mockEngine
            .Setup(e => e.RemoveGameFromCartAsync("gta", It.IsAny<Guid>()))
            .Returns(Task.CompletedTask);

        var result = await CreateController().RemoveFromCart("gta");

        Assert.IsType<OkResult>(result);
    }

    [Fact]
    public async Task GetCart_ReturnsOkWithItems()
    {
        _mockEngine
            .Setup(e => e.GetCartAsync(It.IsAny<Guid>()))
            .ReturnsAsync([new OrderGameDto(Guid.NewGuid(), 10, 1, 0)]);

        var result = await CreateController().GetCart();

        var ok = Assert.IsType<OkObjectResult>(result);
        var items = Assert.IsAssignableFrom<IEnumerable<OrderGameDto>>(ok.Value);
        Assert.Single(items);
    }

    [Fact]
    public async Task GetCart_Empty_ReturnsOkWithEmptyList()
    {
        _mockEngine
            .Setup(e => e.GetCartAsync(It.IsAny<Guid>()))
            .ReturnsAsync([]);

        var result = await CreateController().GetCart();

        var ok = Assert.IsType<OkObjectResult>(result);
        var items = Assert.IsAssignableFrom<IEnumerable<OrderGameDto>>(ok.Value);
        Assert.Empty(items);
    }

    [Fact]
    public async Task GetOrders_ReturnsOkWithOrders()
    {
        _mockEngine
            .Setup(e => e.GetOrdersAsync(It.IsAny<Guid>()))
            .ReturnsAsync([new OrderSummaryDto(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow)]);

        var result = await CreateController().GetOrders();

        var ok = Assert.IsType<OkObjectResult>(result);
        var orders = Assert.IsAssignableFrom<IEnumerable<OrderSummaryDto>>(ok.Value);
        Assert.Single(orders);
    }

    [Fact]
    public async Task GetOrderById_OrderExists_ReturnsOk()
    {
        var id = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.GetOrderByIdAsync(id, It.IsAny<Guid>(), It.IsAny<bool>()))
            .ReturnsAsync(new OrderSummaryDto(id, Guid.NewGuid(), DateTime.UtcNow));

        var result = await CreateController().GetOrderById(id);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.IsType<OrderSummaryDto>(ok.Value);
    }

    [Fact]
    public async Task GetOrderById_OrderNotFound_ReturnsNotFound()
    {
        _mockEngine
            .Setup(e => e.GetOrderByIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<bool>()))
            .ReturnsAsync((OrderSummaryDto?)null);

        var result = await CreateController().GetOrderById(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetOrderDetails_ReturnsOkWithDetails()
    {
        var id = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.GetOrderDetailsAsync(id, It.IsAny<Guid>(), It.IsAny<bool>()))
            .ReturnsAsync([new OrderGameDto(Guid.NewGuid(), 15, 2, 10)]);

        var result = await CreateController().GetOrderDetails(id);

        var ok = Assert.IsType<OkObjectResult>(result);
        var details = Assert.IsAssignableFrom<IEnumerable<OrderGameDto>>(ok.Value);
        Assert.Single(details);
    }

    [Fact]
    public async Task GetPaymentMethods_ReturnsOkWithMethods()
    {
        var methods = new PaymentMethodsResponseDto(
        [
            new PaymentMethodDto("url", "Bank", "desc"),
            new PaymentMethodDto("url", "IBox terminal", "desc"),
            new PaymentMethodDto("url", "Visa", "desc"),
        ]);

        _mockEngine
            .Setup(e => e.GetPaymentMethodsAsync())
            .ReturnsAsync(methods);

        var result = await CreateController().GetPaymentMethods();

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.IsType<PaymentMethodsResponseDto>(ok.Value);
    }

    [Fact]
    public async Task ShipOrder_ReturnsOk_WhenEngineReturnsTrue()
    {
        var orderId = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.ShipOrderAsync(orderId))
            .ReturnsAsync(true);

        var result = await CreateController().ShipOrder(orderId);

        Assert.IsType<OkResult>(result);
    }

    [Fact]
    public async Task ShipOrder_ReturnsNotFound_WhenEngineReturnsFalse()
    {
        var orderId = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.ShipOrderAsync(orderId))
            .ReturnsAsync(false);

        var result = await CreateController().ShipOrder(orderId);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UpdateOrderDetailQuantity_ReturnsOk_WhenUpdated()
    {
        var detailId = Guid.NewGuid();
        var updated = new OrderGameDto(detailId, 20, 3, 0);

        _mockEngine
            .Setup(e => e.UpdateOrderDetailQuantityAsync(
                detailId,
                It.IsAny<Guid>(),
                3))
            .ReturnsAsync(updated);

        var result = await CreateController().UpdateOrderDetailQuantity(
            detailId,
            new Requests.UpdateOrderQuantityRequest
            {
                Quantity = 3,
            });

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.IsType<OrderGameDto>(ok.Value);
    }

    [Fact]
    public async Task UpdateOrderDetailQuantity_ReturnsNotFound_WhenEngineReturnsNull()
    {
        var detailId = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.UpdateOrderDetailQuantityAsync(
                detailId,
                It.IsAny<Guid>(),
                3))
            .ReturnsAsync((OrderGameDto?)null);

        var result = await CreateController().UpdateOrderDetailQuantity(
            detailId,
            new Requests.UpdateOrderQuantityRequest
            {
                Quantity = 3,
            });

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task DeleteOrderDetail_ReturnsNoContent_WhenDeleted()
    {
        var detailId = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.DeleteOrderDetailAsync(detailId, It.IsAny<Guid>()))
            .ReturnsAsync(true);

        var result = await CreateController().DeleteOrderDetail(detailId);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task DeleteOrderDetail_ReturnsNotFound_WhenEngineReturnsFalse()
    {
        var detailId = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.DeleteOrderDetailAsync(detailId, It.IsAny<Guid>()))
            .ReturnsAsync(false);

        var result = await CreateController().DeleteOrderDetail(detailId);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task AddOrderDetail_ReturnsOkWithItem()
    {
        var orderId = Guid.NewGuid();
        var added = new OrderGameDto(Guid.NewGuid(), 25, 1, 0);

        _mockEngine
            .Setup(e => e.AddOrderDetailAsync(orderId, "gta", It.IsAny<Guid>()))
            .ReturnsAsync(added);

        var result = await CreateController().AddOrderDetail(orderId, "gta");

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.IsType<OrderGameDto>(ok.Value);
    }

    [Fact]
    public async Task GetOrderById_RegularUser_PassesIsPrivilegedFalse()
    {
        var orderId = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.GetOrderByIdAsync(orderId, It.IsAny<Guid>(), false))
            .ReturnsAsync(new OrderSummaryDto(orderId, Guid.NewGuid(), DateTime.UtcNow));

        var result = await CreateController("User").GetOrderById(orderId);

        Assert.IsType<OkObjectResult>(result);

        _mockEngine.Verify(
            e => e.GetOrderByIdAsync(orderId, It.IsAny<Guid>(), false),
            Times.Once);
    }

    [Fact]
    public async Task GetOrderById_Administrator_PassesIsPrivilegedTrue()
    {
        var orderId = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.GetOrderByIdAsync(orderId, It.IsAny<Guid>(), true))
            .ReturnsAsync(new OrderSummaryDto(orderId, Guid.NewGuid(), DateTime.UtcNow));

        var result = await CreateController("Administrator").GetOrderById(orderId);

        Assert.IsType<OkObjectResult>(result);

        _mockEngine.Verify(
            e => e.GetOrderByIdAsync(orderId, It.IsAny<Guid>(), true),
            Times.Once);
    }

    [Fact]
    public async Task GetOrderDetails_Manager_PassesIsPrivilegedTrue()
    {
        var orderId = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.GetOrderDetailsAsync(orderId, It.IsAny<Guid>(), true))
            .ReturnsAsync([new OrderGameDto(Guid.NewGuid(), 10, 1, 0)]);

        var result = await CreateController("Manager").GetOrderDetails(orderId);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.IsAssignableFrom<IEnumerable<OrderGameDto>>(ok.Value);

        _mockEngine.Verify(
            e => e.GetOrderDetailsAsync(orderId, It.IsAny<Guid>(), true),
            Times.Once);
    }

    [Fact]
    public async Task GetOrderDetails_RegularUser_PassesIsPrivilegedFalse()
    {
        var orderId = Guid.NewGuid();

        _mockEngine
            .Setup(e => e.GetOrderDetailsAsync(orderId, It.IsAny<Guid>(), false))
            .ReturnsAsync([new OrderGameDto(Guid.NewGuid(), 10, 1, 0)]);

        var result = await CreateController("User").GetOrderDetails(orderId);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.IsAssignableFrom<IEnumerable<OrderGameDto>>(ok.Value);

        _mockEngine.Verify(
            e => e.GetOrderDetailsAsync(orderId, It.IsAny<Guid>(), false),
            Times.Once);
    }

    private OrdersController CreateController(string role = "User")
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new(ClaimTypes.Name, "Test User"),
            new(ClaimTypes.Role, role),
        };

        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var user = new ClaimsPrincipal(identity);

        return new OrdersController(_mockEngine.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = user,
                },
            },
        };
    }
}
