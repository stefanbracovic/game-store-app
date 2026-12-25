using System.Globalization;
using System.Text.RegularExpressions;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using GameStore.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/orders")]
public class OrdersController(IOrderEngine orderEngine) : ControllerBase
{
    private readonly IOrderEngine _orderEngine = orderEngine;

    [Authorize(Policy = "CanEditOrders")]
    [HttpDelete("cart/{key}")]
    public async Task<IActionResult> RemoveFromCart(string key)
    {
        await _orderEngine.RemoveGameFromCartAsync(key, User.GetUserId());
        return Ok();
    }

    [Authorize]
    [HttpGet("cart")]
    public async Task<IActionResult> GetCart()
    {
        var cart = await _orderEngine.GetCartAsync(User.GetUserId());
        return Ok(cart);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetOrders()
    {
        var orders = await _orderEngine.GetOrdersAsync(User.GetUserId());
        return Ok(orders);
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetOrderById(Guid id)
    {
        var isPrivileged = User.IsInAnyRole("Administrator", "Manager");
        var order = await _orderEngine.GetOrderByIdAsync(id, User.GetUserId(), isPrivileged);
        return order is null ? NotFound() : Ok(order);
    }

    [Authorize]
    [HttpGet("{id:guid}/details")]
    public async Task<IActionResult> GetOrderDetails(Guid id)
    {
        var isPrivileged = User.IsInAnyRole("Administrator", "Manager");
        var details = await _orderEngine.GetOrderDetailsAsync(id, User.GetUserId(), isPrivileged);
        return Ok(details);
    }

    [Authorize]
    [HttpGet("payment-methods")]
    public async Task<IActionResult> GetPaymentMethods()
    {
        var methods = await _orderEngine.GetPaymentMethodsAsync();
        return Ok(methods);
    }

    [Authorize(Policy = "CanViewOrderHistory")]
    [HttpGet("history")]
    public async Task<IActionResult> GetOrderHistory([FromQuery] string? start, [FromQuery] string? end)
    {
        var startDate = ParseBrowserDateOrNull(start);
        var endDate = ParseBrowserDateOrNull(end);

        var history = await _orderEngine.GetOrderHistoryAsync(startDate, endDate);
        return Ok(history);
    }

    [Authorize(Policy = "CanEditOrders")]
    [HttpPost("{id:guid}/ship")]
    public async Task<IActionResult> ShipOrder(Guid id)
    {
        var shipped = await _orderEngine.ShipOrderAsync(id);
        return shipped ? Ok() : NotFound();
    }

    [Authorize]
    [HttpPatch("details/{id:guid}/quantity")]
    public async Task<IActionResult> UpdateOrderDetailQuantity(Guid id, [FromBody] UpdateOrderQuantityRequest request)
    {
        var updated = await _orderEngine.UpdateOrderDetailQuantityAsync(id, User.GetUserId(), request.Quantity);
        return updated is null ? NotFound() : Ok(updated);
    }

    [Authorize]
    [HttpDelete("details/{id:guid}")]
    public async Task<IActionResult> DeleteOrderDetail(Guid id)
    {
        var deleted = await _orderEngine.DeleteOrderDetailAsync(id, User.GetUserId());
        return deleted ? NoContent() : NotFound();
    }

    [Authorize]
    [HttpPost("{id:guid}/details/{key}")]
    public async Task<IActionResult> AddOrderDetail(Guid id, string key)
    {
        var result = await _orderEngine.AddOrderDetailAsync(id, key, User.GetUserId());
        return Ok(result);
    }

    private static DateTime? ParseBrowserDateOrNull(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var sanitized = value.Trim();

        var bracketIndex = sanitized.IndexOf(" (", StringComparison.Ordinal);
        if (bracketIndex >= 0)
        {
            sanitized = sanitized[..bracketIndex];
        }

        sanitized = BrowserDateOffsetRegex.Replace(sanitized, match =>
        {
            var sign = string.IsNullOrWhiteSpace(match.Groups[1].Value) ? "+" : match.Groups[1].Value;
            var hours = match.Groups[2].Value;
            var minutes = match.Groups[3].Value;
            return $"{sign}{hours}:{minutes}";
        });

        return DateTimeOffset.TryParse(
            sanitized,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces,
            out var parsed)
            ? parsed.Date
            : null;
    }

    private static readonly Regex BrowserDateOffsetRegex =
        new(@"\bGMT\s*([+-]?)(\d{2})(\d{2})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
}