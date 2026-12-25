using GameStore.Engine.DTO;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PublishersController(IPublisherEngine engine) : ControllerBase
{
    private readonly IPublisherEngine _engine = engine;

    [Authorize(Policy = "CanAddGame")]
    [HttpPost]
    public async Task<IActionResult> CreatePublisher([FromBody] CreatePublisherRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var dto = request.Publisher;
            var created = await _engine.CreatePublisherAsync(dto);

            return CreatedAtAction(
                nameof(GetPublisherByCompanyName),
                new { companyName = created.CompanyName },
                created);
        }
        catch (ConflictException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [Authorize(Policy = "CanUpdateGame")]
    [HttpPut]
    public async Task<IActionResult> UpdatePublisher([FromBody] UpdatePublisherRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var dto = request.Publisher;

        var updated = await _engine.UpdatePublisherAsync(new UpdatePublisherDto
        {
            Id = dto.Id,
            CompanyName = dto.CompanyName,
            HomePage = dto.HomePage,
            Description = dto.Description,
        });

        return Ok(updated);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllPublisher()
    {
        var publishers = await _engine.GetAllPublisherAsync();
        return Ok(publishers);
    }

    [AllowAnonymous]
    [HttpGet("{companyName}")]
    public async Task<IActionResult> GetPublisherByCompanyName(string companyName)
    {
        var publisher = await _engine.GetPublisherByCompanyNameAsync(companyName);
        return publisher is null ? NotFound() : Ok(publisher);
    }

    [AllowAnonymous]
    [HttpGet("{companyName}/games")]
    public async Task<IActionResult> GetGamesByPublisherName(string companyName)
    {
        var publisher = await _engine.GetPublisherByCompanyNameAsync(companyName);
        if (publisher is null)
        {
            return NotFound();
        }

        var games = await _engine.GetGamesByPublisherNameAsync(companyName);
        return Ok(games);
    }

    [AllowAnonymous]
    [HttpGet("/api/games/{key}/publisher")]
    public async Task<IActionResult> GetPublisherByGameKey(string key)
    {
        var publisher = await _engine.GetPublisherByGameKeyAsync(key);
        return publisher is null ? NotFound() : Ok(publisher);
    }

    [Authorize(Policy = "CanDeleteGame")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeletePublisher(Guid id)
    {
        await _engine.DeletePublisherAsync(id);
        return NoContent();
    }
}