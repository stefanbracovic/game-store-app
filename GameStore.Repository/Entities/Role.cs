namespace GameStore.Repository.Entities;

public class Role
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<RolePermission> RolePermissions { get; set; } = [];

    public ICollection<UserRole> UserRoles { get; set; } = [];
}