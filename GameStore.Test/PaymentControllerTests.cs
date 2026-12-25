using GameStore.Controllers;
using GameStore.Engine.DTO;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace GameStore.Test;

public class PaymentControllerTests
{
    private readonly Mock<IPaymentEngine> _mockEngine = new();

    [Fact]
    public async Task Payment_BankMethod_ReturnsFileResult()
    {
        var pdfBytes = new byte[] { 1, 2, 3 };
        var request = new PaymentRequest("Bank");

        _mockEngine.Setup(e => e.ProcessPaymentAsync(request))
            .ReturnsAsync(new PaymentResult("Bank", pdfBytes));

        var result = await CreateController().Payment(request);

        var fileResult = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/pdf", fileResult.ContentType);
        Assert.Equal("invoice.pdf", fileResult.FileDownloadName);
        Assert.Equal(pdfBytes, fileResult.FileContents);
    }

    [Fact]
    public async Task Payment_IBoxMethod_ReturnsOkWithResult()
    {
        var terminalResult = new BoxPaymentResultDto(
            UserId: "user-1",
            OrderId: "order-1",
            PaymentDate: "acc-1",
            Sum: 99);

        var request = new PaymentRequest("IBox terminal");

        _mockEngine.Setup(e => e.ProcessPaymentAsync(request))
            .ReturnsAsync(new PaymentResult("IBox terminal", terminalResult));

        var result = await CreateController().Payment(request);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(ok.Value);

        var messageProperty = ok.Value.GetType().GetProperty("message");
        Assert.NotNull(messageProperty);

        var value = Assert.IsType<BoxPaymentResultDto>(messageProperty!.GetValue(ok.Value));
        Assert.Equal("user-1", value.UserId);
    }

    [Fact]
    public async Task Payment_VisaMethod_ReturnsOk()
    {
        var visa = new VisaModel("John Doe", "4111111111111111", 12, 2027, 123);
        var request = new PaymentRequest("Visa", visa);

        _mockEngine.Setup(e => e.ProcessPaymentAsync(request))
            .ReturnsAsync(new PaymentResult("Visa", "OK"));

        var result = await CreateController().Payment(request);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public async Task Payment_UnknownMethod_ReturnsBadRequest()
    {
        var request = new PaymentRequest("Bitcoin");

        _mockEngine.Setup(e => e.ProcessPaymentAsync(request))
            .ThrowsAsync(new ValidationDomainException("Unknown payment method: Bitcoin"));

        await Assert.ThrowsAsync<ValidationDomainException>(() =>
            CreateController().Payment(request));
    }

    [Fact]
    public async Task Payment_EngineThrows_ExceptionPropagates()
    {
        var request = new PaymentRequest("Bank");

        _mockEngine.Setup(e => e.ProcessPaymentAsync(request))
            .ThrowsAsync(new Exception("Payment failed"));

        await Assert.ThrowsAsync<Exception>(() => CreateController().Payment(request));
    }

    private PaymentController CreateController() =>
        new(_mockEngine.Object);
}