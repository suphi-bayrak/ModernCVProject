using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ModernCVProject.Application.Users;

namespace ModernCVProject.Infrastructure.Identity;

/// <summary>Kapalı hesap giriş yapamaz.</summary>
internal sealed class AppUserConfirmation : IUserConfirmation<AppUser>
{
    public Task<bool> IsConfirmedAsync(UserManager<AppUser> manager, AppUser user) => Task.FromResult(user.IsActive);
}

/// <summary>Panelde görünen adı ve iki adımlı girişin kurulu olduğunu oturuma ekler.</summary>
internal sealed class AppClaimsFactory(
    UserManager<AppUser> users, RoleManager<IdentityRole<int>> roles, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser, IdentityRole<int>>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(ClaimTypes.GivenName, user.Name));
        if (user.TwoFactorEnabled) identity.AddClaim(new Claim(TwoFactorClaim.Type, TwoFactorClaim.Value));
        return identity;
    }
}
