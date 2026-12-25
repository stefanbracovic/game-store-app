using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/sync")]
public class SyncController(ISyncHealthService syncHealthService) : ControllerBase
{
    private readonly ISyncHealthService _syncHealthService = syncHealthService;

    [HttpGet("health")]
    public async Task<ActionResult<SyncHealthDto>> GetHealthAsync(
        CancellationToken cancellationToken = default)
    {
        var dto = await _syncHealthService.GetHealthAsync(cancellationToken);
        return Ok(dto);
    }
}