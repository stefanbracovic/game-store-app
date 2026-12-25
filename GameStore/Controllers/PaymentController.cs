using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/orders")]
public class PaymentController(IPaymentEngine paymentEngine) : ControllerBase
{
    private readonly IPaymentEngine _paymentEngine = paymentEngine;

    [Authorize]
    [HttpPost("payment")]
    public async Task<IActionResult> Payment([FromBody] PaymentRequest request)
    {
        var result = await _paymentEngine.ProcessPaymentAsync(request);

        return result.PaymentMethod switch
        {
            "Bank" => File((byte[])result.Details!, "application/pdf", "invoice.pdf"),
            "IBox terminal" => Ok(new { message = result.Details }),
            "Visa" => Ok(new { message = result.Details }),
            _ => BadRequest(new { message = "Unknown payment method." }),
        };
    }
}