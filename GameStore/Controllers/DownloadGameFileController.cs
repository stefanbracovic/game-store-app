using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GameStore.Controllers;

[ApiController]
[Route("api/games")]
public sealed class DownloadGameFileController(IGameFileService fileService) : ControllerBase
{
    private readonly IGameFileService _fileService = fileService;

    [HttpGet("{key}/file")]
    public async Task<IActionResult> Download(string key, CancellationToken ct)
    {
        var result = await _fileService.GetGameFileByKeyAsync(key, ct);
        return File(result.Content, result.ContentType, result.FileName);
    }
}
