using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Users;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Data;

namespace ModernCVProject.Infrastructure.Identity;

internal sealed class SetupService(IConfiguration configuration, AppDbContext db, UserManager<AppUser> users) : ISetupService
{
    private const int MinKeyLength = 16;

    private string Key => configuration["Setup:Key"]?.Trim() ?? "";

    public bool IsOpen => Key.Length >= MinKeyLength;

    public async Task CompleteAsync(SetupRequest request, CancellationToken ct = default)
    {
        if (!IsOpen) throw new NotFoundException("Kurulum kapalı.");
        Validation.Ensure(request);
        if (!CryptographicOperations.FixedTimeEquals(Hash(request.Key.Trim()), Hash(Key)))
            throw new ValidationFailedException(nameof(request.Key), "Kurulum anahtarı hatalı.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            user = new AppUser { Name = request.Name.Trim(), Email = request.Email.Trim(), UserName = request.Email.Trim() };
            UserService.Check(await users.CreateAsync(user, request.Password));
        }
        else
        {
            user.Name = request.Name.Trim();
            user.IsActive = true;
            UserService.Check(await users.UpdateAsync(user));
            await UserService.SetPasswordAsync(users, user, request.Password);
            await TwoFactor.ResetAsync(users, user); // telefonunu kaybeden tek yönetici de böyle geri girer
            UserService.Check(await users.RemoveFromRolesAsync(user, await users.GetRolesAsync(user)));
        }
        UserService.Check(await users.AddToRoleAsync(user, nameof(UserRole.Admin)));
        await transaction.CommitAsync(ct);
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
