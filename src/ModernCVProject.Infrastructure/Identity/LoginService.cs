using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Users;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Data;

namespace ModernCVProject.Infrastructure.Identity;

internal sealed partial class LoginService(
    SignInManager<AppUser> signIn, UserManager<AppUser> users, AppDbContext db, TimeProvider clock, ILogger<LoginService> logger) : ILoginService
{
    public async Task LoginAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            // Hesabın olup olmadığı yanıt süresinden anlaşılmasın
            users.PasswordHasher.HashPassword(new AppUser(), password);
            LogFailed(logger, "bilinmeyen hesap");
            throw new OperationFailedException("E-posta veya şifre hatalı.");
        }

        // Şifre doğru değilse hesabın kapalı olduğu da söylenmez
        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            LogFailed(logger, "kilitli hesap");
            throw new OperationFailedException("Çok fazla hatalı deneme yapıldı. 10 dakika sonra yeniden deneyin.");
        }
        if (result.IsNotAllowed && await users.CheckPasswordAsync(user, password))
            throw new OperationFailedException("Bu hesap kapalı. Yöneticiye başvurun.");
        if (!result.Succeeded)
        {
            LogFailed(logger, "hatalı şifre");
            throw new OperationFailedException("E-posta veya şifre hatalı.");
        }

        user.LastLoginAt = clock.GetUtcNow().UtcDateTime;
        UserService.Check(await users.UpdateAsync(user));
        db.ActivityLogs.Add(new ActivityLog { At = user.LastLoginAt.Value, UserId = user.Id, Text = $"{user.Name} giriş yaptı" });
        await db.SaveChangesAsync();
        await signIn.SignInAsync(user, isPersistent: false);
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Giriş başarısız: {Reason}")]
    private static partial void LogFailed(ILogger logger, string reason);
}
