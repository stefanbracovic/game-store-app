using GameStore.Engine.DTO;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository.Entities;
using GameStore.Repository.Enums;
using GameStore.Repository.Interfaces;
using Microsoft.Extensions.Configuration;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GameStore.Engine.Engine;

public class PaymentEngine(
    IOrderRepository orderRepository,
    IPaymentMicroserviceClient microservice,
    IConfiguration config,
    ICurrentUserService currentUserService) : IPaymentEngine
{
    private readonly IOrderRepository _orderRepository = orderRepository;
    private readonly IPaymentMicroserviceClient _microservice = microservice;
    private readonly IConfiguration _config = config;
    private readonly ICurrentUserService _currentUserService = currentUserService;

    public async Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request)
    {
        var customerId = _currentUserService.GetUserId();

        var order = await _orderRepository.GetOpenOrderByCustomerIdAsync(customerId)
            ?? throw new NotFoundException("No open cart found.");

        if (string.IsNullOrWhiteSpace(request.Method))
        {
            throw new ValidationDomainException("Payment method is required.");
        }

        if (request.Method == "Visa" && request.Model is null)
        {
            throw new ValidationDomainException("Visa payment model is required.");
        }

        if (order.OrderGames.Count == 0)
        {
            throw new ValidationDomainException("Cart is empty.");
        }

        try
        {
            decimal sum = order.OrderGames.Sum(og =>
                og.Price * og.Quantity * (1 - ((og.Discount ?? 0) / 100m)));

            PaymentResult result = request.Method switch
            {
                "Bank" => new PaymentResult("Bank", HandleBankPayment(order, sum, customerId)),
                "IBox terminal" => new PaymentResult(
                    "IBox terminal",
                    await _microservice.PayByIBoxAsync(customerId, order.Id, sum)),
                "Visa" => new PaymentResult(
                    "Visa",
                    await HandleVisaAsync(order, sum, request.Model!, customerId)),
                _ => throw new ValidationDomainException($"Unknown payment method: {request.Method}"),
            };

            order.Status = OrderStatus.Paid;
            order.Date = DateTime.UtcNow;
            await _orderRepository.SaveChangesAsync();

            return result;
        }
        catch
        {
            order.Status = OrderStatus.Open;
            await _orderRepository.SaveChangesAsync();
            throw;
        }
    }

    private byte[] HandleBankPayment(Order order, decimal sum, Guid customerId)
    {
        int validityDays = _config.GetValue("BankPayment:InvoiceValidityDays", 3);
        var creationDate = DateTime.UtcNow;
        var validUntil = creationDate.AddDays(validityDays);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(12));

                page.Content().Column(col =>
                {
                    col.Item().Text("GAME STORE — PAYMENT INVOICE")
                        .FontSize(20)
                        .Bold();

                    col.Item().PaddingTop(20).Text($"User ID: {customerId}");
                    col.Item().Text($"Order ID: {order.Id}");
                    col.Item().Text($"Creation Date: {creationDate:yyyy-MM-dd HH:mm} UTC");
                    col.Item().Text($"Valid Until: {validUntil:yyyy-MM-dd} UTC");
                    col.Item().Text($"Total Sum: {sum:F2}");
                });
            });
        });

        return document.GeneratePdf();
    }

    private async Task<string> HandleVisaAsync(Order order, decimal sum, VisaModel card, Guid customerId)
    {
        await _microservice.PayByVisaAsync(customerId, order.Id, sum, card);
        return "OK";
    }
}