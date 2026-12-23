using Microsoft.AspNetCore.Identity;

namespace ModernCVProject.Infrastructure.Identity;

public sealed class AppUser : IdentityUser<int>
{
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
}
