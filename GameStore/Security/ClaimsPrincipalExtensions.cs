using System.Security.Claims;

namespace GameStore.Security;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("User id claim is missing.");
        return Guid.Parse(value);
    }

    public static bool IsInAnyRole(this ClaimsPrincipal user, params string[] roles) =>
        roles.Any(user.IsInRole);
}