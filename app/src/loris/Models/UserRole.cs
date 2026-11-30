using Microsoft.AspNetCore.Identity;

namespace Loris.Models;

public class UserRole : IdentityRole<Guid>
{
    public UserRole()
    {
        Id = Guid.CreateVersion7();
    }

    public UserRole(string roleName)
        : this()
    {
        Name = roleName;
    }
}

public enum Role
{
    Admin,
    Viewer,
}
