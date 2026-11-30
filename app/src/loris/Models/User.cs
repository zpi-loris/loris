using Microsoft.AspNetCore.Identity;

namespace Loris.Models;

public partial class User : IdentityUser<Guid>
{
    public User()
    {
        Id = Guid.CreateVersion7();
        SecurityStamp = Guid.NewGuid().ToString();
    }

    public User(string userName)
        : this()
    {
        UserName = userName;
    }

    public Role ApplicationRole { get; set; }
}
