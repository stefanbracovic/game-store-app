using System.Security.Claims;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using Microsoft.AspNetCore.Http;

namespace GameStore.Engine.Engine;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    public Guid GetUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException("User is not authenticated.");
        }

        var userIdValue = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return string.IsNullOrWhiteSpace(userIdValue) || !Guid.TryParse(userIdValue, out var userId)
            ? throw new ValidationDomainException("Authenticated user id is missing or invalid.")
            : userId;
    }

    public string? GetUserName()
        => _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Name)?.Value;

    public bool IsAuthenticated()
        => _httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;
}