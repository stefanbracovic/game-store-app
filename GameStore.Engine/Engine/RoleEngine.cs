using GameStore.Engine.DTO;
using GameStore.Engine.Exceptions;
using GameStore.Engine.Interfaces;
using GameStore.Repository.Entities;
using GameStore.Repository.Enums;
using GameStore.Repository.Interfaces;

namespace GameStore.Engine.Engine;

public class RoleEngine(IRoleRepository repository) : IRoleEngine
{
    private readonly IRoleRepository _repository = repository;

    public async Task<List<RoleDto>> GetAllAsync()
    {
        var roles = await _repository.GetAllAsync();

        return [.. roles.Select(r => new RoleDto
        {
            Id = r.Id,
            Name = r.Name,
        })];
    }

    public async Task<RoleDto?> GetByIdAsync(Guid id)
    {
        var role = await _repository.GetByIdAsync(id);

        return role is null
            ? null
            : new RoleDto
            {
                Id = role.Id,
                Name = role.Name,
            };
    }

    public async Task<RoleDto> CreateAsync(CreateRoleRequestDto dto)
    {
        if (await _repository.ExistsByNameAsync(dto.Role.Name))
        {
            throw new ValidationDomainException("Role already exists.");
        }

        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = dto.Role.Name,
            RolePermissions = [.. dto.Permissions
                .Distinct()
                .Select(p => new RolePermission
                {
                    Id = Guid.NewGuid(),
                    Permission = Enum.Parse<Permission>(p, true),
                })],
        };

        await _repository.AddAsync(role);
        await _repository.SaveChangesAsync();

        return new RoleDto
        {
            Id = role.Id,
            Name = role.Name,
        };
    }

    public async Task<RoleDto> UpdateAsync(UpdateRoleRequestDto dto)
    {
        var role = await _repository.GetByIdAsync(dto.Role.Id)
            ?? throw new NotFoundException("Role not found.");

        if (!string.Equals(role.Name, dto.Role.Name, StringComparison.OrdinalIgnoreCase)
            && await _repository.ExistsByNameAsync(dto.Role.Name))
        {
            throw new ValidationDomainException("Role already exists.");
        }

        role.Name = dto.Role.Name;
        role.RolePermissions.Clear();

        foreach (var permissionName in dto.Permissions.Distinct())
        {
            if (!Enum.TryParse<Permission>(permissionName, true, out var permission))
            {
                throw new ValidationDomainException($"Invalid permission: {permissionName}");
            }

            role.RolePermissions.Add(new RolePermission
            {
                Id = Guid.NewGuid(),
                RoleId = role.Id,
                Permission = permission,
            });
        }

        await _repository.SaveChangesAsync();

        return new RoleDto
        {
            Id = role.Id,
            Name = role.Name,
        };
    }

    public async Task DeleteAsync(Guid id)
    {
        var role = await _repository.GetByIdAsync(id)
            ?? throw new NotFoundException("Role not found.");

        await _repository.DeleteAsync(role);
        await _repository.SaveChangesAsync();
    }

    public Task<List<string>> GetPermissionsAsync()
    {
        return Task.FromResult(
            Enum.GetNames<Permission>().ToList());
    }

    public async Task<List<string>> GetPermissionsByRoleIdAsync(Guid roleId)
    {
        var role = await _repository.GetByIdAsync(roleId)
            ?? throw new NotFoundException("Role not found.");

        return [.. role.RolePermissions
            .Select(x => x.Permission.ToString())
            .Distinct()
            .OrderBy(x => x)];
    }
}