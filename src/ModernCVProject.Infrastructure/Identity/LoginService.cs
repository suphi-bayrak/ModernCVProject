using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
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
    internal const string LockedOut = "Çok fazla hatalı deneme yapıldı. 10 dakika sonra yeniden deneyin.";
    private const string WrongCode = "Kod hatalı veya süresi dolmuş. Uygulamadaki yeni kodu yazın.";
    private const string StartAgain = "Giriş süresi doldu. E-posta ve şifrenizle yeniden başlayın.";

    public async Task<LoginStep> StartAsync(string email, string password)
    {
        var user = await CheckPasswordAsync(email, password);
        if (!user.TwoFactorEnabled && string.IsNullOrEmpty(await users.GetAuthenticatorKeyAsync(user)))
            UserService.Check(await users.ResetAuthenticatorKeyAsync(user));

        var identity = new ClaimsIdentity(IdentityConstants.TwoFactorUserIdScheme);
        identity.AddClaim(new Claim(ClaimTypes.Name, user.Id.ToString(CultureInfo.InvariantCulture)));
        identity.AddClaim(new Claim(ClaimTypes.Hash, await users.GetSecurityStampAsync(user)));
        await signIn.Context.SignInAsync(IdentityConstants.TwoFactorUserIdScheme, new ClaimsPrincipal(identity));
        return user.TwoFactorEnabled ? LoginStep.EnterCode : LoginStep.SetUpCode;
    }

    public async Task<TwoFactorKey?> GetSetupKeyAsync()
    {
        if (await FindWaitingUserAsync() is not { TwoFactorEnabled: false } user) return null;
        var key = await users.GetAuthenticatorKeyAsync(user);
        var issuer = signIn.Context.Request.Host.Host;
        var uri = $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(user.Email!)}?secret={key}&issuer={Uri.EscapeDataString(issuer)}&digits=6";
        return new TwoFactorKey(key!, uri);
    }

    public async Task<IReadOnlyList<string>> CompleteSetupAsync(string code)
    {
        if (await FindWaitingUserAsync() is not { TwoFactorEnabled: false } user) throw new OperationFailedException(StartAgain);
        await CheckCodeAsync(user, code);
        UserService.Check(await users.SetTwoFactorEnabledAsync(user, true));
        var codes = await TwoFactor.NewRecoveryCodesAsync(users, user);
        await SignInAsync(user, "iki adımlı girişi kurdu");
        return codes;
    }

    public async Task<bool> IsWaitingForCodeAsync() => await FindWaitingUserAsync() is { TwoFactorEnabled: true };

    public async Task VerifyCodeAsync(string code)
    {
        var user = await RequireWaitingUserAsync();
        await CheckCodeAsync(user, code);
        await SignInAsync(user, "giriş yaptı");
    }

    public async Task UseRecoveryCodeAsync(string code)
    {
        var user = await RequireWaitingUserAsync();
        if (await users.IsLockedOutAsync(user)) throw new OperationFailedException(LockedOut);
        if (!(await users.RedeemTwoFactorRecoveryCodeAsync(user, code.Trim())).Succeeded)
        {
            await FailAsync(user, "hatalı kurtarma kodu");
            throw new OperationFailedException("Kurtarma kodu hatalı veya daha önce kullanılmış.");
        }
        await SignInAsync(user, "kurtarma koduyla giriş yaptı");
    }

    public async Task LoginAsync(string email, string password, string? code)
    {
        var user = await CheckPasswordAsync(email, password);
        if (!user.TwoFactorEnabled) throw new OperationFailedException("Önce yönetim paneline girip iki adımlı girişi kurun.");
        if (string.IsNullOrWhiteSpace(code)) throw new OperationFailedException("Doğrulama kodu gerekli.");
        await CheckCodeAsync(user, code);
        await SignInAsync(user, "giriş yaptı");
    }

    public Task LogoutAsync() => signIn.SignOutAsync();

    private async Task<AppUser> CheckPasswordAsync(string email, string password)
    {
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null)
        {
            // Hesabın olup olmadığı yanıt süresinden anlaşılmasın
            users.PasswordHasher.HashPassword(new AppUser(), password);
            LogFailed(logger, "bilinmeyen hesap");
            throw new OperationFailedException("E-posta veya şifre hatalı.");
        }

        // Şifre doğru değilse hesabın kapalı olduğu da söylenmez.
        // İki adımlı giriş kuruluysa doğru şifre hata sayacını sıfırlamaz, kod denemeleri de sayılır.
        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            LogFailed(logger, "kilitli hesap");
            throw new OperationFailedException(LockedOut);
        }
        if (result.IsNotAllowed && await users.CheckPasswordAsync(user, password))
            throw new OperationFailedException("Bu hesap kapalı. Yöneticiye başvurun.");
        if (!result.Succeeded)
        {
            LogFailed(logger, "hatalı şifre");
            throw new OperationFailedException("E-posta veya şifre hatalı.");
        }
        return user;
    }

    private async Task CheckCodeAsync(AppUser user, string code)
    {
        if (await users.IsLockedOutAsync(user)) throw new OperationFailedException(LockedOut);
        if (await TwoFactor.IsValidAsync(users, user, code)) return;
        await FailAsync(user, "hatalı kod");
        throw new OperationFailedException(WrongCode);
    }

    private async Task FailAsync(AppUser user, string reason)
    {
        LogFailed(logger, reason);
        UserService.Check(await users.AccessFailedAsync(user));
        if (await users.IsLockedOutAsync(user)) throw new OperationFailedException(LockedOut);
    }

    private async Task SignInAsync(AppUser user, string action)
    {
        UserService.Check(await users.ResetAccessFailedCountAsync(user));
        user.LastLoginAt = clock.GetUtcNow().UtcDateTime;
        UserService.Check(await users.UpdateAsync(user));
        db.ActivityLogs.Add(new ActivityLog { At = user.LastLoginAt.Value, UserId = user.Id, Text = $"{user.Name} {action}" });
        await db.SaveChangesAsync();
        await signIn.Context.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
        await signIn.SignInAsync(user, isPersistent: false);
    }

    private async Task<AppUser> RequireWaitingUserAsync() =>
        await FindWaitingUserAsync() is { TwoFactorEnabled: true } user ? user : throw new OperationFailedException(StartAgain);

    /// <summary>Şifre adımını geçen kullanıcı. Bu arada şifresi değiştiyse veya hesabı kapandıysa null.</summary>
    private async Task<AppUser?> FindWaitingUserAsync()
    {
        var ticket = await signIn.Context.AuthenticateAsync(IdentityConstants.TwoFactorUserIdScheme);
        if (ticket.Principal?.FindFirst(ClaimTypes.Name)?.Value is not { } id) return null;
        var user = await users.FindByIdAsync(id);
        return user is { IsActive: true } && ticket.Principal.FindFirst(ClaimTypes.Hash)?.Value == await users.GetSecurityStampAsync(user)
            ? user : null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Giriş başarısız: {Reason}")]
    private static partial void LogFailed(ILogger logger, string reason);
}
