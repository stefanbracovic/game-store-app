using GameStore.Engine.DTO;
using GameStore.Engine.DTO.Auth;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository.Entities;
using GameStore.Repository.Enums;
using GameStore.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GameStore.Engine.Engine;

public class UserEngine(
    IAuthMicroserviceClient authMicroserviceClient,
    IPermissionEngine permissionEngine,
    IUserRepository userRepository,
    IJwtTokenService jwtTokenService)
    : IUserEngine
{
    private readonly IAuthMicroserviceClient _authMicroserviceClient = authMicroserviceClient;
    private readonly IPermissionEngine _permissionEngine = permissionEngine;
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IJwtTokenService _jwtTokenService = jwtTokenService;

    private static readonly Dictionary<string, Permission[]> AccessMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Users"] = [Permission.ManageUsers],
        ["Roles"] = [Permission.ManageRoles],
        ["Games"] = [Permission.ViewGame],
        ["DeletedGames"] = [Permission.ViewDeletedGames],
        ["Comments"] = [Permission.ManageComments],
        ["Orders"] = [Permission.EditOrders],
        ["Genre"] = [Permission.ViewGame],
        ["Publishers"] = [Permission.ViewGame],
        ["Platforms"] = [Permission.ViewGame],
    };

    public async Task<List<UserDto>> GetUsersAsync()
    {
        var users = await _userRepository.GetUsersAsync();

        return [.. users.Select(user => new UserDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
        })];
    }

    public async Task<UserDto?> GetUserByIdAsync(Guid id)
    {
        var user = await _userRepository.GetByIdAsync(id);

        return user is null
            ? null
            : new UserDto
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
            };
    }

    public async Task CreateUserAsync(CreateUserRequestDto request)
    {
        var authRequest = new CreateUserDto
        {
            Email = request.User.Email,
            FirstName = request.User.FirstName,
            LastName = request.User.LastName,
            Password = request.Password,
            ConfirmPassword = request.ConfirmPassword,
        };

        await _authMicroserviceClient.CreateUserAsync(authRequest);

        var users = await _authMicroserviceClient.GetUsersAsync();

        var createdUser = users.FirstOrDefault(u =>
            string.Equals(u.Email, authRequest.Email, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException(
                $"Created user was not found in auth service. Requested email: {authRequest.Email}");
        var localUserId = Guid.NewGuid();

        await _userRepository.CreateAsync(new User
        {
            Id = localUserId,
            Email = createdUser.Email,
            FirstName = createdUser.FirstName,
            LastName = createdUser.LastName,
            IsDeleted = false,
        });

        await _userRepository.SaveChangesAsync();

        await _userRepository.AssignRolesAsync(localUserId, request.Roles);
        await _userRepository.SaveChangesAsync();
    }

    public async Task UpdateUserAsync(UpdateUserRequestDto request)
    {
        await _authMicroserviceClient.UpdateUserAsync(request);
        await _userRepository.AssignRolesAsync(request.User.Id, request.Roles);
        await _userRepository.SaveChangesAsync();
    }

    public async Task DeleteUserAsync(Guid id)
    {
        await _authMicroserviceClient.DeleteUserAsync(id);
    }

    public async Task<List<RoleDto>> GetUserRolesAsync(Guid id)
    {
        var roles = await _userRepository.GetRolesAsync(id);

        return [.. roles.Select(r => new RoleDto
        {
            Id = r.Id,
            Name = r.Name,
        })];
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
    {
        var authUser = await _authMicroserviceClient.LoginAsync(new AuthServiceLoginRequestDto
        {
            Email = request.Model.Login,
            Password = request.Model.Password,
        });

        var users = await _authMicroserviceClient.GetUsersAsync();

        var matchedUser = users.FirstOrDefault(u =>
            string.Equals(u.Email, authUser.Email, StringComparison.OrdinalIgnoreCase)) ?? throw new ValidationDomainException("Authenticated user was not found in auth service users list.");
        var token = _jwtTokenService.GenerateToken(matchedUser.Id, authUser);

        return new LoginResponseDto
        {
            Token = token,
        };
    }

    public async Task<AccessResponseDto> CheckAccessAsync(Guid userId, AccessRequestDto request)
    {
        var permissions = await _permissionEngine.GetEffectivePermissionsAsync(userId);

        if (!AccessMap.TryGetValue(request.TargetPage, out var requiredPermissions))
        {
            return new AccessResponseDto { HasAccess = false };
        }

        var hasAccess = requiredPermissions.All(permissions.Contains);

        return new AccessResponseDto
        {
            HasAccess = hasAccess,
        };
    }
}