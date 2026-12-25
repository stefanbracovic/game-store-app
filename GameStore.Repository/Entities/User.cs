namespace GameStore.Repository.Entities;

public class User
{
    public Guid Id { get; set; }

    public string Email { get; set; } = null!;

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public bool IsDeleted { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = [];
}