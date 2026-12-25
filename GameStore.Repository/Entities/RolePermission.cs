using GameStore.Repository.Enums;

namespace GameStore.Repository.Entities;

public class RolePermission
{
    public Guid Id { get; set; }

    public Guid RoleId { get; set; }

    public Permission Permission { get; set; }

    public Role Role { get; set; } = null!;
}