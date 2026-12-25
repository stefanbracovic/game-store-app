using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/auth-debug")]
public class AuthDebugController : ControllerBase
{
    [Authorize]
    [HttpGet("claims")]
#pragma warning disable S6968
    public IActionResult GetClaims()
#pragma warning restore S6968
    {
        var claims = User.Claims.Select(c => new
        {
            c.Type,
            c.Value,
        });

        return Ok(claims);
    }
}