using System.Globalization;
using Microsoft.AspNetCore.Identity;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Users;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Data;

namespace ModernCVProject.Infrastructure.Identity;

internal static class TwoFactor
{
    private const int RecoveryCodeCount = 10;

    /// <summary>Uygulamalar kodu "123 456" biçiminde gösterir, boşluk ve tire önemsizdir.</summary>
    public static string Clean(string? code) => string.Concat((code ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-'));

    public static Task<bool> IsValidAsync(UserManager<AppUser> users, AppUser user, string? code) =>
        users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, Clean(code));

    public static async Task<IReadOnlyList<string>> NewRecoveryCodesAsync(UserManager<AppUser> users, AppUser user) =>
        [.. await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount) ?? []];

    /// <summary>Eski telefonu ve kurtarma kodlarını geçersiz kılar, açık oturumları kapatır.</summary>
    public static async Task ResetAsync(UserManager<AppUser> users, AppUser user)
    {
        UserService.Check(await users.SetTwoFactorEnabledAsync(user, false));
        UserService.Check(await users.ResetAuthenticatorKeyAsync(user));
        await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 0);
    }
}

internal sealed class SecurityService(UserManager<AppUser> users, AppDbContext db, ICurrentUser me, TimeProvider clock) : ISecurityService
{
    public async Task<int> CountRecoveryCodesAsync(CancellationToken ct = default) =>
        await users.CountRecoveryCodesAsync(await FindMeAsync());

    public async Task<IReadOnlyList<string>> RenewRecoveryCodesAsync(PasswordConfirmation confirmation, CancellationToken ct = default)
    {
        var user = await ConfirmAsync(confirmation);
        var codes = await TwoFactor.NewRecoveryCodesAsync(users, user);
        await LogAsync($"{user.Name} kurtarma kodlarını yeniledi", ct);
        return codes;
    }

    public async Task ResetDeviceAsync(PasswordConfirmation confirmation, CancellationToken ct = default)
    {
        var user = await ConfirmAsync(confirmation);
        await TwoFactor.ResetAsync(users, user);
        await LogAsync($"{user.Name} iki adımlı girişini sıfırladı", ct);
    }

    private async Task<AppUser> FindMeAsync()
    {
        me.EnsureCanRead();
        return await users.FindByIdAsync(me.Id!.Value.ToString(CultureInfo.InvariantCulture)) ?? throw new NotFoundException();
    }

    private async Task<AppUser> ConfirmAsync(PasswordConfirmation confirmation)
    {
        Validation.Ensure(confirmation);
        var user = await FindMeAsync();
        if (await users.IsLockedOutAsync(user)) throw new OperationFailedException(LoginService.LockedOut);
        if (await users.CheckPasswordAsync(user, confirmation.Password)) return user;
        await users.AccessFailedAsync(user);
        throw new ValidationFailedException(nameof(confirmation.Password), "Şifre hatalı.");
    }

    private async Task LogAsync(string text, CancellationToken ct)
    {
        db.ActivityLogs.Add(new ActivityLog { At = clock.GetUtcNow().UtcDateTime, UserId = me.Id, Text = text });
        await db.SaveChangesAsync(ct);
    }
}
