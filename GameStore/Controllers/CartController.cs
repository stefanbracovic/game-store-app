using GameStore.Engine.Interfaces;
using GameStore.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/games")]
public class CartController(IOrderEngine orderEngine) : ControllerBase
{
    private readonly IOrderEngine _orderEngine = orderEngine;

    [Authorize]
    [HttpPost("{key}/buy")]
    public async Task<IActionResult> BuyGame(string key)
    {
        await _orderEngine.AddGameToCartAsync(key, User.GetUserId());
        return Ok();
    }
}