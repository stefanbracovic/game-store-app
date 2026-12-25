using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PlatformsController(IPlatformEngine platformEngine, IGameEngine gameEngine) : ControllerBase
{
    private readonly IPlatformEngine _platformEngine = platformEngine;
    private readonly IGameEngine _gameEngine = gameEngine;

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var platformDto = await _platformEngine.GetByIdAsync(id);
        return platformDto == null ? NotFound() : Ok(platformDto);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllPlatforms()
    {
        var platforms = await _platformEngine.GetAllPlatformsAsync();
        return Ok(platforms);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/games")]
    public async Task<IActionResult> GetGamesByPlatformId(Guid id)
    {
        var exists = await _platformEngine.PlatformExistsAsync(id);
        if (!exists)
        {
            return NotFound($"Platform with id {id} does not exist.");
        }

        var games = await _gameEngine.GetGamesByPlatformIdAsync(id);
        return Ok(games);
    }

    [Authorize(Policy = "CanAddGame")]
    [HttpPost]
    public async Task<IActionResult> CreatePlatform([FromBody] CreatePlatformRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var input = new CreatePlatformDto
        {
            Type = request.Platform.Type,
        };

        try
        {
            var created = await _platformEngine.CreateAsync(input);
            return Created($"/api/platforms/{created.Id}", created);
        }
        catch (ArgumentException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "CanUpdateGame")]
    [HttpPut]
    public async Task<IActionResult> UpdatePlatform([FromBody] UpdatePlatformRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Platform.Type))
        {
            return BadRequest("Platform type is required.");
        }

        try
        {
            var updated = await _platformEngine.UpdatePlatformAsync(request.Platform);
            return updated == null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "CanDeleteGame")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await _platformEngine.DeleteAsync(id);
        return !deleted ? NotFound() : NoContent();
    }
}