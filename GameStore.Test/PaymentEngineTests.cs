using GameStore.Engine.DTO;
using GameStore.Engine.Engine;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository.Entities;
using GameStore.Repository.Enums;
using GameStore.Repository.Interfaces;
using Microsoft.Extensions.Configuration;
using Moq;
using QuestPDF.Infrastructure;
using Xunit;

namespace GameStore.Test;

public class PaymentEngineTests
{
    private readonly Mock<IOrderRepository> _orderRepo = new();
    private readonly Mock<IPaymentMicroserviceClient> _microservice = new();
    private readonly Mock<ICurrentUserService> _currentUserService = new();
    private readonly IConfiguration _config;
    private readonly Guid _customerId = Guid.Parse("5aa1c97e-e6b3-497c-8e00-270e96aa0b63");

    public PaymentEngineTests()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var settings = new Dictionary<string, string?>
        {
            ["StubCustomerId"] = _customerId.ToString(),
            ["BankPayment:InvoiceValidityDays"] = "3",
        };

        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(settings!)
            .Build();
    }

    [Fact]
    public async Task ProcessPaymentAsync_NoOpenOrder_ThrowsNotFoundException()
    {
        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(_customerId))
            .ReturnsAsync((Order?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            CreateEngine().ProcessPaymentAsync(new PaymentRequest("Bank")));
    }

    [Fact]
    public async Task ProcessPaymentAsync_EmptyMethod_ThrowsValidationDomainException()
    {
        var order = CreateOpenOrder();

        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(order);

        await Assert.ThrowsAsync<ValidationDomainException>(() =>
            CreateEngine().ProcessPaymentAsync(new PaymentRequest(" ")));
    }

    [Fact]
    public async Task ProcessPaymentAsync_VisaWithoutModel_ThrowsValidationDomainException()
    {
        var order = CreateOpenOrder();

        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(order);

        await Assert.ThrowsAsync<ValidationDomainException>(() =>
            CreateEngine().ProcessPaymentAsync(new PaymentRequest("Visa")));
    }

    [Fact]
    public async Task ProcessPaymentAsync_UnknownMethod_ThrowsValidationDomainException_AndRestoresOrderStatus()
    {
        var order = CreateOpenOrder();

        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(order);

        await Assert.ThrowsAsync<ValidationDomainException>(() =>
            CreateEngine().ProcessPaymentAsync(new PaymentRequest("Bitcoin")));

        Assert.Equal(OrderStatus.Open, order.Status);
        _orderRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_Bank_ReturnsPdf_AndMarksOrderPaid()
    {
        var order = CreateOpenOrder();

        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(order);

        var result = await CreateEngine().ProcessPaymentAsync(new PaymentRequest("Bank"));

        Assert.Equal("Bank", result.PaymentMethod);

        var bytes = Assert.IsType<byte[]>(result.Details);
        Assert.NotEmpty(bytes);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.True(order.Date <= DateTime.UtcNow);
        _orderRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_IBox_ReturnsMicroserviceResult_AndMarksOrderPaid()
    {
        var order = CreateOpenOrder();
        var boxResult = new BoxPaymentResultDto("user", "order", "date", 180);

        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(order);

        _microservice.Setup(m => m.PayByIBoxAsync(It.IsAny<Guid>(), order.Id, 180m))
            .ReturnsAsync(boxResult);

        var result = await CreateEngine().ProcessPaymentAsync(new PaymentRequest("IBox terminal"));

        Assert.Equal("IBox terminal", result.PaymentMethod);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(boxResult, result.Details);
        _orderRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_Visa_CallsMicroservice_AndMarksOrderPaid()
    {
        var order = CreateOpenOrder();
        var visa = new VisaModel("John Doe", "4111111111111111", 12, 2027, 123);

        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(order);

        _microservice
            .Setup(m => m.PayByVisaAsync(It.IsAny<Guid>(), order.Id, 180m, It.IsAny<VisaModel>()))
            .Returns(Task.CompletedTask);

        var result = await CreateEngine().ProcessPaymentAsync(new PaymentRequest("Visa", visa));

        Assert.Equal("Visa", result.PaymentMethod);
        Assert.Equal("OK", result.Details);
        Assert.Equal(OrderStatus.Paid, order.Status);

        _microservice.Verify(
            m => m.PayByVisaAsync(It.IsAny<Guid>(), order.Id, 180m, It.IsAny<VisaModel>()),
            Times.Once);

        _orderRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_IBoxFails_RestoresOrderStatusAndRethrows()
    {
        var order = CreateOpenOrder();

        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(order);

        _microservice.Setup(m => m.PayByIBoxAsync(It.IsAny<Guid>(), order.Id, 180m))
            .ThrowsAsync(new ValidationDomainException("IBox failed"));

        await Assert.ThrowsAsync<ValidationDomainException>(() =>
            CreateEngine().ProcessPaymentAsync(new PaymentRequest("IBox terminal")));

        Assert.Equal(OrderStatus.Open, order.Status);
        _orderRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ProcessPaymentAsync_VisaFails_RestoresOrderStatusAndRethrows()
    {
        var order = CreateOpenOrder();
        var visa = new VisaModel("John Doe", "4111111111111111", 12, 2027, 123);

        _orderRepo.Setup(r => r.GetOpenOrderByCustomerIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(order);

        _microservice
            .Setup(m => m.PayByVisaAsync(It.IsAny<Guid>(), order.Id, 180m, It.IsAny<VisaModel>()))
            .ThrowsAsync(new ValidationDomainException("Visa failed"));

        await Assert.ThrowsAsync<ValidationDomainException>(() =>
            CreateEngine().ProcessPaymentAsync(new PaymentRequest("Visa", visa)));

        Assert.Equal(OrderStatus.Open, order.Status);
        _orderRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    private PaymentEngine CreateEngine() =>
        new(_orderRepo.Object, _microservice.Object, _config, _currentUserService.Object);

    private static Order CreateOpenOrder()
    {
        return new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = Guid.Parse("5aa1c97e-e6b3-497c-8e00-270e96aa0b63"),
            Status = OrderStatus.Open,
            OrderGames =
            [
                new OrderGame
                {
                    ProductId = Guid.NewGuid(),
                    Price = 100m,
                    Quantity = 2,
                    Discount = 10,
                },
            ],
        };
    }
}