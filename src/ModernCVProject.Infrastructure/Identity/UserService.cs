using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Users;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Data;

namespace ModernCVProject.Infrastructure.Identity;

internal sealed class UserService(AppDbContext db, UserManager<AppUser> users, ICurrentUser me, TimeProvider clock) : IUserService
{
    public async Task<PagedResult<UserDto>> ListAsync(ListQuery query, CancellationToken ct = default)
    {
        me.EnsureAdmin();
        var source = Rows();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var text = query.Search.Trim();
            source = source.Where(x => x.User.Name.Contains(text) || x.User.Email!.Contains(text));
        }
        if (Enum.TryParse<UserRole>(query.Group, true, out var role)) source = source.Where(x => x.Role == role.ToString());

        var size = Math.Clamp(query.PageSize, 1, ListQuery.MaxPageSize);
        var total = await source.CountAsync(ct);
        var page = Math.Clamp(query.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)size)));
        var sorted = (query.Sort, query.Desc) switch
        {
            ("email", false) => source.OrderBy(x => x.User.Email),
            ("email", true) => source.OrderByDescending(x => x.User.Email),
            ("group", false) => source.OrderBy(x => x.Role),
            ("group", true) => source.OrderByDescending(x => x.Role),
            ("date", false) => source.OrderBy(x => x.User.LastLoginAt),
            ("date", true) => source.OrderByDescending(x => x.User.LastLoginAt),
            ("status", false) => source.OrderBy(x => x.User.IsActive),
            ("status", true) => source.OrderByDescending(x => x.User.IsActive),
            (_, true) => source.OrderByDescending(x => x.User.Name),
            _ => source.OrderBy(x => x.User.Name),
        };
        var rows = await sorted.ThenBy(x => x.User.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<UserDto>([.. rows.Select(ToDto)], total, page, size);
    }

    public async Task<UserDto> GetAsync(int id, CancellationToken ct = default)
    {
        me.EnsureAdmin();
        return await LoadAsync(id, ct);
    }

    public Task<UserDto> GetMeAsync(CancellationToken ct = default)
    {
        me.EnsureCanRead();
        return LoadAsync(me.Id!.Value, ct);
    }

    public async Task<UserDto> CreateAsync(UserDto dto, CancellationToken ct = default)
    {
        me.EnsureAdmin();
        dto.Id = 0;
        Validation.Ensure(dto);
        var user = new AppUser();
        Apply(dto, user);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        Check(await users.CreateAsync(user, dto.Password!));
        Check(await users.AddToRoleAsync(user, dto.Role.ToString()));
        await LogAsync($"{user.Name} eklendi", ct);
        await transaction.CommitAsync(ct);
        return await LoadAsync(user.Id, ct);
    }

    public async Task<UserDto> UpdateAsync(int id, UserDto dto, CancellationToken ct = default)
    {
        me.EnsureAdmin();
        dto.Id = id;
        Validation.Ensure(dto);
        if (id == me.Id && (dto.Role != UserRole.Admin || !dto.IsActive))
            throw new ValidationFailedException(nameof(dto.Role), "Kendi yönetici yetkinizi veya hesabınızı kapatamazsınız.");

        if (id == me.Id && dto.ResetTwoFactor)
            throw new ValidationFailedException(nameof(dto.ResetTwoFactor), "Kendi telefonunuzu sağ üstteki menüden, Giriş güvenliği penceresinden değiştirin.");

        var user = await FindAsync(id);
        var currentRoles = await users.GetRolesAsync(user);
        var roleChanged = !currentRoles.Contains(dto.Role.ToString());
        var accessChanged = roleChanged || user.IsActive != dto.IsActive;
        Apply(dto, user);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        Check(await users.UpdateAsync(user));
        if (roleChanged)
        {
            Check(await users.RemoveFromRolesAsync(user, currentRoles));
            Check(await users.AddToRoleAsync(user, dto.Role.ToString()));
        }
        if (!string.IsNullOrEmpty(dto.Password)) await SetPasswordAsync(users, user, dto.Password);
        if (dto.ResetTwoFactor) await TwoFactor.ResetAsync(users, user);
        if (accessChanged) Check(await users.UpdateSecurityStampAsync(user)); // açık oturumlar yeni yetkiyle yenilensin
        await LogAsync($"{user.Name} güncellendi", ct);
        await transaction.CommitAsync(ct);
        return await LoadAsync(id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        me.EnsureAdmin();
        if (id == me.Id) throw new OperationFailedException("Kendi hesabınızı silemezsiniz.");
        var user = await FindAsync(id);
        Check(await users.DeleteAsync(user));
        await LogAsync($"{user.Name} silindi", ct);
    }

    public async Task<bool> UpdateProfileAsync(ProfileDto dto, CancellationToken ct = default)
    {
        me.EnsureCanRead();
        Validation.Ensure(dto);
        var user = await FindAsync(me.Id!.Value);
        var changesPassword = !string.IsNullOrEmpty(dto.NewPassword);
        if (changesPassword)
        {
            var result = await users.ChangePasswordAsync(user, dto.CurrentPassword!, dto.NewPassword!);
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
                throw new ValidationFailedException(nameof(dto.CurrentPassword), "Şu anki şifre hatalı.");
            Check(result);
        }
        user.Name = dto.Name.Trim();
        Check(await users.UpdateAsync(user));
        await LogAsync($"{user.Name} profilini güncelledi", ct);
        return changesPassword;
    }

    internal static async Task SetPasswordAsync(UserManager<AppUser> users, AppUser user, string password)
    {
        var token = await users.GeneratePasswordResetTokenAsync(user);
        Check(await users.ResetPasswordAsync(user, token, password));
        Check(await users.SetLockoutEndDateAsync(user, null));
    }

    internal static void Check(IdentityResult result)
    {
        if (result.Succeeded) return;
        var error = result.Errors.First();
        throw error.Code switch
        {
            nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName) =>
                new ValidationFailedException(nameof(UserDto.Email), "Bu e-posta başka bir kullanıcıda kayıtlı."),
            nameof(IdentityErrorDescriber.InvalidUserName) or nameof(IdentityErrorDescriber.InvalidEmail) =>
                new ValidationFailedException(nameof(UserDto.Email), "Geçerli bir e-posta yazın."),
            var code when code.StartsWith("Password", StringComparison.Ordinal) =>
                new ValidationFailedException(nameof(UserDto.Password), PasswordRules.Message),
            nameof(IdentityErrorDescriber.ConcurrencyFailure) =>
                new OperationFailedException("Kayıt bu sırada başka biri tarafından değiştirildi. Yeniden deneyin."),
            _ => new InvalidOperationException($"Identity hatası: {error.Code} {error.Description}"),
        };
    }

    private sealed class Row
    {
        public required AppUser User { get; init; }
        public string? Role { get; init; }
    }

    private IQueryable<Row> Rows() => db.Users.AsNoTracking().Select(u => new Row
    {
        User = u,
        Role = (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId == u.Id select r.Name).FirstOrDefault(),
    });

    private async Task<UserDto> LoadAsync(int id, CancellationToken ct) =>
        ToDto(await Rows().FirstOrDefaultAsync(x => x.User.Id == id, ct) ?? throw new NotFoundException());

    private async Task<AppUser> FindAsync(int id) =>
        await users.FindByIdAsync(id.ToString(System.Globalization.CultureInfo.InvariantCulture)) ?? throw new NotFoundException();

    private static void Apply(UserDto dto, AppUser user)
    {
        user.Name = dto.Name.Trim();
        user.Email = user.UserName = dto.Email.Trim();
        user.IsActive = dto.IsActive;
    }

    private static UserDto ToDto(Row row) => new()
    {
        Id = row.User.Id, Name = row.User.Name, Email = row.User.Email ?? "", IsActive = row.User.IsActive,
        LastLoginAt = row.User.LastLoginAt,
        Role = Enum.TryParse<UserRole>(row.Role, out var role) ? role : UserRole.Viewer,
    };

    private async Task LogAsync(string text, CancellationToken ct)
    {
        db.ActivityLogs.Add(new ActivityLog { At = clock.GetUtcNow().UtcDateTime, UserId = me.Id, Text = text });
        await db.SaveChangesAsync(ct);
    }
}
