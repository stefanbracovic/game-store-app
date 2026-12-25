using System.Security.Claims;
using GameStore.Repository.Interfaces;
using Microsoft.AspNetCore.Authentication;

namespace GameStore.Security;

public class DatabaseClaimsTransformation(
    IUserRepository userRepository,
    IPermissionRepository permissionRepository) : IClaimsTransformation
{
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IPermissionRepository _permissionRepository = permissionRepository;

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity is not ClaimsIdentity identity || !identity.IsAuthenticated)
        {
            return principal;
        }

        if (identity.HasClaim(c => c.Type == "gs_claims_loaded" && c.Value == "true"))
        {
            return principal;
        }

        var email =
            identity.FindFirst(ClaimTypes.Email)?.Value ??
            identity.FindFirst("email")?.Value ??
            identity.FindFirst(ClaimTypes.Name)?.Value;

        if (string.IsNullOrWhiteSpace(email))
        {
            return principal;
        }

        var user = await _userRepository.GetByEmailAsync(email);
        if (user is null)
        {
            return principal;
        }

        var enrichedIdentity = new ClaimsIdentity(identity.AuthenticationType, ClaimTypes.Name, ClaimTypes.Role);

        foreach (var claim in identity.Claims)
        {
            enrichedIdentity.AddClaim(claim);
        }

        enrichedIdentity.AddClaim(new Claim("gs_claims_loaded", "true"));
        enrichedIdentity.RemoveClaim(enrichedIdentity.FindFirst(ClaimTypes.NameIdentifier)!);

        enrichedIdentity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
        enrichedIdentity.AddClaim(new Claim("local_user_id", user.Id.ToString()));

        var roles = await _userRepository.GetRolesAsync(user.Id);
        foreach (var role in roles.Where(role => !enrichedIdentity.HasClaim(ClaimTypes.Role, role.Name)))
        {
            enrichedIdentity.AddClaim(new Claim(ClaimTypes.Role, role.Name));
        }

        var permissions = await _permissionRepository.GetPermissionNamesByUserIdAsync(user.Id);
        foreach (var permission in permissions.Where(permission => !enrichedIdentity.HasClaim("permission", permission)))
        {
            enrichedIdentity.AddClaim(new Claim("permission", permission));
        }

        return new ClaimsPrincipal(enrichedIdentity);
    }
}