using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/games")]
[Authorize]
public class GamesController(
    IGameEngine gameEngine,
    IGameReadService gameReadService) : ControllerBase
{
    private readonly IGameEngine _gameEngine = gameEngine;
    private readonly IGameReadService _gameReadService = gameReadService;

    [AllowAnonymous]
    [HttpGet("pagination-options")]
    public async Task<IActionResult> GetPaginationOptionsAsync()
    {
        var result = await _gameEngine.GetPaginationOptionsAsync();
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("sorting-options")]
    public async Task<IActionResult> GetSortingOptionsAsync()
    {
        var result = await _gameEngine.GetSortingOptionsAsync();
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("publish-date-options")]
    public async Task<IActionResult> GetPublishDateOptionsAsync()
    {
        var result = await _gameEngine.GetPublishDateOptionsAsync();
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllGamesAsync(
        [FromQuery] GameFilterRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        request ??= new GameFilterRequest();
        var games = await _gameReadService.GetGamesAsync(request, cancellationToken);
        return Ok(games);
    }

    [Authorize(Policy = "CanViewDeletedGames")]
    [HttpGet("deleted")]
    public async Task<IActionResult> GetDeletedGamesAsync()
    {
        var games = await _gameEngine.GetDeletedGamesAsync();
        return Ok(games);
    }

    [AllowAnonymous]
    [HttpGet("{key}")]
    public async Task<IActionResult> GetByKeyAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        await _gameEngine.IncrementViewByKeyAsync(key, cancellationToken);

        var game = await _gameReadService.GetByKeyAsync(key, cancellationToken);
        return game is null ? NotFound() : Ok(game);
    }

    [AllowAnonymous]
    [HttpGet("find/{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        await _gameEngine.IncrementViewAsync(id, cancellationToken);

        var game = await _gameReadService.GetByIdAsync(id, cancellationToken);
        return game is null ? NotFound() : Ok(game);
    }

    [AllowAnonymous]
    [HttpGet("{key}/genres")]
    public async Task<IActionResult> GetGenresByGameKeyAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        var genres = await _gameReadService.GetGenresByGameKeyAsync(key, cancellationToken);
        return Ok(genres);
    }

    [AllowAnonymous]
    [HttpGet("{key}/platforms")]
    public async Task<IActionResult> GetPlatformsByGameKeyAsync(
        string key,
        CancellationToken cancellationToken = default)
    {
        var platforms = await _gameReadService.GetPlatformsByGameKeyAsync(key, cancellationToken);
        return Ok(platforms);
    }

    [AllowAnonymous]
    [HttpGet("genres/{id:guid}/games")]
    public async Task<IActionResult> GetGamesByGenreIdAsync(Guid id)
    {
        var games = await _gameEngine.GetGamesByGenreIdAsync(id);
        return Ok(games);
    }

    [AllowAnonymous]
    [HttpGet("platforms/{id:guid}/games")]
    public async Task<IActionResult> GetGamesByPlatformIdAsync(Guid id)
    {
        var games = await _gameEngine.GetGamesByPlatformIdAsync(id);
        return Ok(games);
    }

    [AllowAnonymous]
    [HttpGet("count")]
    public async Task<IActionResult> GetTotalGamesCountAsync()
    {
        var count = await _gameEngine.GetTotalGamesCountAsync();
        return Ok(count);
    }

    [Authorize(Policy = "CanAddGame")]
    [HttpPost]
    public async Task<ActionResult<GameDto>> CreateAsync([FromBody] CreateGameRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var input = new CreateGameDto
        {
            Name = request.Game.Name,
            Key = request.Game.Key,
            Description = request.Game.Description,
            Price = request.Game.Price,
            UnitInStock = request.Game.UnitInStock,
            Discount = request.Game.Discount,
            PublisherId = request.Publisher,
            GenreIds = request.Genres,
            PlatformIds = request.Platforms,
            Image = request.Image,
        };

        if (!await _gameEngine.PublisherExistsAsync(input.PublisherId))
        {
            return BadRequest("Publisher does not exist.");
        }

        if (!await _gameEngine.GenresExistAsync(input.GenreIds))
        {
            return BadRequest("One or more genres are invalid.");
        }

        if (!await _gameEngine.PlatformsExistAsync(input.PlatformIds))
        {
            return BadRequest("One or more platforms are invalid.");
        }

        try
        {
            var created = await _gameEngine.CreateAsync(input);
            return Created($"/api/games/{created.Id}", created);
        }
        catch (ArgumentException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "CanUpdateGame")]
    [HttpPut]
    public async Task<ActionResult<GameDto>> UpdateGameAsync([FromBody] UpdateGameRequest request)
    {
        var dto = new UpdateGameDto
        {
            Id = request.Game.Id,
            Name = request.Game.Name,
            Key = request.Game.Key,
            Description = request.Game.Description,
            Price = request.Game.Price,
            UnitInStock = request.Game.UnitInStock,
            Discount = request.Game.Discount,
            PublisherId = request.Publisher,
            Genres = request.Genres,
            Platforms = request.Platforms,
            Image = request.Image,
        };

        try
        {
            var updated = await _gameEngine.UpdateGameAsync(dto);
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    [Authorize(Policy = "CanDeleteGame")]
    [HttpDelete("{key}")]
    public async Task<IActionResult> DeleteByKeyAsync(string key)
    {
        var deleted = await _gameEngine.DeleteByKeyAsync(key);
        return !deleted ? NotFound() : NoContent();
    }

    [AllowAnonymous]
    [HttpGet("{key}/image")]
    public async Task<IActionResult> GetImageAsync(
    string key,
    CancellationToken cancellationToken = default)
    {
        var image = await _gameEngine.GetImageByKeyAsync(key, cancellationToken);
        return image is null ? NotFound() : File(image.Value.Bytes, image.Value.ContentType);
    }
}