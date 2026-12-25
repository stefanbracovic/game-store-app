using GameStore.Engine.DTO;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[Route("api/[controller]")]
[ApiController]
public class GenresController(IGenreEngine genreEngine) : ControllerBase
{
    private readonly IGenreEngine _genreEngine = genreEngine;

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id)
    {
        var genre = await _genreEngine.GetByIdAsync(id);
        return genre is null ? NotFound() : Ok(genre);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllGenresAsync()
    {
        var genres = await _genreEngine.GetAllGenresAsync();
        return Ok(genres);
    }

    [Authorize(Policy = "CanAddGame")]
    [HttpPost]
    public async Task<IActionResult> CreateGenre([FromBody] CreateGenreRequest request)
    {
        if (request?.Genre == null)
        {
            return BadRequest("Missing genre object.");
        }

        var dto = request.Genre;

        var input = new CreateGenreDto
        {
            Name = dto.Name,
            ParentGenreId = Guid.TryParse(dto.ParentGenreId, out var parsed) ? parsed : null,
        };

        var created = await _genreEngine.CreateAsync(input);
        return Ok(created);
    }

    [Authorize(Policy = "CanUpdateGame")]
    [HttpPut]
    public async Task<IActionResult> UpdateGenre([FromBody] UpdateGenreRequest request)
    {
        if (request?.Genre == null)
        {
            return BadRequest();
        }

        var updated = await _genreEngine.UpdateGenreAsync(request.Genre);
        return Ok(updated);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/genres")]
    public async Task<IActionResult> GetSubGenresByParentId(Guid id)
    {
        var parent = await _genreEngine.GetByIdAsync(id);
        if (parent is null)
        {
            return NotFound();
        }

        var subGenres = await _genreEngine.GetByParentIdAsync(id);
        return Ok(subGenres);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/games")]
    public async Task<IActionResult> GetGamesByGenreId(Guid id)
    {
        var genre = await _genreEngine.GetByIdAsync(id);
        if (genre is null)
        {
            return NotFound();
        }

        var games = await _genreEngine.GetGamesByGenreIdAsync(id);
        return Ok(games);
    }

    [Authorize(Policy = "CanDeleteGame")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Missing genre id.");
        }

        var deleted = await _genreEngine.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}