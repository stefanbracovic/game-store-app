using System.Net.Http.Json;
using GameStore.Engine.DTO;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using Microsoft.Extensions.Configuration;

namespace GameStore.Engine.Engine;

public class PaymentMicroserviceClient(
    HttpClient http,
    IConfiguration config) : IPaymentMicroserviceClient
{
    private readonly HttpClient _http = http;
    private readonly string _iboxEndpoint = config["PaymentMicroservice:IBoxEndpoint"]!;
    private readonly string _visaEndpoint = config["PaymentMicroservice:VisaEndpoint"]!;

    public async Task<BoxPaymentResultDto> PayByIBoxAsync(Guid userId, Guid orderId, decimal sum)
    {
        var payload = new
        {
            transactionAmount = sum,
            accountNumber = userId,
            invoiceNumber = orderId,
        };

        var response = await _http.PostAsJsonAsync(_iboxEndpoint, payload);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new ValidationDomainException($"IBox payment failed: {error}");
        }

        var raw = (await response.Content.ReadFromJsonAsync<BoxApiResponse>())!;

        return new BoxPaymentResultDto(
            UserId: raw.AccountId.ToString(),
            OrderId: raw.InvoiceNumber.ToString(),
            PaymentDate: raw.AccountNumber.ToString(),
            Sum: raw.Amount);
    }

    public async Task PayByVisaAsync(Guid userId, Guid orderId, decimal sum, VisaModel card)
    {
        var payload = new
        {
            transactionAmount = sum,
            cardHolderName = card.Holder,
            cardNumber = card.CardNumber,
            expirationMonth = card.MonthExpire,
            expirationYear = card.YearExpire,
            cvv = card.Cvv2,
        };

        var response = await _http.PostAsJsonAsync(_visaEndpoint, payload);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new ValidationDomainException($"Visa payment failed: {error}");
        }
    }
}