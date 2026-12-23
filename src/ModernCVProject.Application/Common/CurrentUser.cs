using System.Security.Claims;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Common;

public interface ICurrentUser
{
    int? Id { get; }
    UserRole? Role { get; }
}

/// <summary>İşlemi yapan kullanıcı. API'de istekten, panelde oturum durumundan doldurulur.</summary>
public sealed class CurrentUser : ICurrentUser
{
    public int? Id { get; private set; }
    public UserRole? Role { get; private set; }

    public void Set(ClaimsPrincipal? principal)
    {
        Id = null;
        Role = null;
        if (principal?.Identity?.IsAuthenticated != true) return;
        if (int.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id)) Id = id;
        if (Enum.TryParse<UserRole>(principal.FindFirst(ClaimTypes.Role)?.Value, out var role)) Role = role;
    }
}

public static class CurrentUserExtensions
{
    public static bool CanWrite(this ICurrentUser user) => user.Role is UserRole.Admin or UserRole.Editor;

    public static void EnsureCanRead(this ICurrentUser user)
    {
        if (user.Role is null) throw new ForbiddenException();
    }

    public static void EnsureCanWrite(this ICurrentUser user)
    {
        if (!user.CanWrite()) throw new ForbiddenException("Kayıtları görebilir, değiştiremezsiniz.");
    }

    public static void EnsureAdmin(this ICurrentUser user)
    {
        if (user.Role != UserRole.Admin) throw new ForbiddenException("Bu işlemi yalnızca Yönetici rolü yapabilir.");
    }
}
