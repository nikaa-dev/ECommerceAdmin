using Microsoft.AspNetCore.Identity;
using System.Collections.Generic; 

namespace src.Models;

public class ApplicationRole : IdentityRole
{
    public string Description { get; set; } = string.Empty;

    public ApplicationRole() : base()
    {
        UserRoles = new HashSet<IdentityUserRole<string>>();
    }

    public ApplicationRole(string name) : base(name)
    {
        UserRoles = new HashSet<IdentityUserRole<string>>();
    }
    //public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<IdentityUserRole<string>> UserRoles { get; set; }
}