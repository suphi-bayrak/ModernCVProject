using System.ComponentModel.DataAnnotations;
using ModernCVProject.Application.Common;
using ModernCVProject.Domain;

namespace ModernCVProject.Application.Users;

public static class PasswordRules
{
    public const int MinLength = 10;
    public const int MaxLength = 100;
    public const string Message = "Şifre en az 10 karakter olmalı.";
}

public sealed class UserDto : IDto, IValidatableObject
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Ad soyad gerekli."), StringLength(100, ErrorMessage = "En fazla {1} karakter yazın.")]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "E-posta gerekli."), MailAddress, StringLength(254, ErrorMessage = "En fazla {1} karakter yazın.")]
    public string Email { get; set; } = "";
    [EnumDataType(typeof(UserRole), ErrorMessage = "Geçersiz rol.")] public UserRole Role { get; set; } = UserRole.Editor;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }

    /// <summary>Yalnızca yazılır. Yeni kullanıcıda zorunlu, düzenlemede boşsa şifre değişmez.</summary>
    [StringLength(PasswordRules.MaxLength, MinimumLength = PasswordRules.MinLength, ErrorMessage = PasswordRules.Message)]
    public string? Password { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Id == 0 && string.IsNullOrEmpty(Password)) yield return new ValidationResult("Şifre gerekli.", [nameof(Password)]);
    }
}

public sealed class ProfileDto : IValidatableObject
{
    [Required(ErrorMessage = "Ad gerekli."), StringLength(100, ErrorMessage = "En fazla {1} karakter yazın.")]
    public string Name { get; set; } = "";
    public string? CurrentPassword { get; set; }
    [StringLength(PasswordRules.MaxLength, MinimumLength = PasswordRules.MinLength, ErrorMessage = PasswordRules.Message)]
    public string? NewPassword { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!string.IsNullOrEmpty(NewPassword) && string.IsNullOrEmpty(CurrentPassword))
            yield return new ValidationResult("Şifreyi değiştirmek için şu anki şifrenizi yazın.", [nameof(CurrentPassword)]);
    }
}

public interface IUserService : ICrudService<UserDto>
{
    Task<UserDto> GetMeAsync(CancellationToken ct = default);
    /// <summary>Dönen değer şifrenin değişip değişmediğidir. Değiştiyse yeniden giriş gerekir.</summary>
    Task<bool> UpdateProfileAsync(ProfileDto dto, CancellationToken ct = default);
}

public sealed class SetupRequest
{
    [Required(ErrorMessage = "Kurulum anahtarı gerekli.")] public string Key { get; set; } = "";
    [Required(ErrorMessage = "Ad soyad gerekli."), StringLength(100, ErrorMessage = "En fazla {1} karakter yazın.")]
    public string Name { get; set; } = "";
    [Required(ErrorMessage = "E-posta gerekli."), MailAddress, StringLength(254, ErrorMessage = "En fazla {1} karakter yazın.")]
    public string Email { get; set; } = "";
    [Required(ErrorMessage = "Şifre gerekli.")]
    [StringLength(PasswordRules.MaxLength, MinimumLength = PasswordRules.MinLength, ErrorMessage = PasswordRules.Message)]
    public string Password { get; set; } = "";
    [Compare(nameof(Password), ErrorMessage = "Şifreler aynı değil.")] public string PasswordAgain { get; set; } = "";
}

/// <summary>
/// İlk yöneticiyi oluşturur. Yalnızca sunucudaki ayar dosyasında Setup:Key varken açıktır,
/// anahtar silinince kapanır. Kayıtlı bir e-postayla kullanılırsa o yöneticinin şifresini yeniler.
/// </summary>
public interface ISetupService
{
    bool IsOpen { get; }
    Task CompleteAsync(SetupRequest request, CancellationToken ct = default);
}

public interface ILoginService
{
    /// <summary>Başarılıysa oturum çerezini yazar, değilse açıklamalı bir hata fırlatır.</summary>
    Task LoginAsync(string email, string password);
    Task LogoutAsync();
}
