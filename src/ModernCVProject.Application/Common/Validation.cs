using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace ModernCVProject.Application.Common;

public static class Validation
{
    /// <summary>DTO kurallarını sunucuda uygular. Formlar da aynı kuralları kullanır.</summary>
    public static void Ensure(object model)
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true)) return;
        throw new ValidationFailedException(results
            .SelectMany(r => r.MemberNames.DefaultIfEmpty(""), (r, field) => (field, message: r.ErrorMessage ?? "Geçersiz değer."))
            .GroupBy(x => x.field)
            .ToDictionary(g => g.Key, g => g.Select(x => x.message).Distinct().ToArray()));
    }

    public static string Clean(string? value) => value?.Trim() ?? "";

    public static string? CleanOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static List<string> Clean(IEnumerable<string>? values) =>
        values?.Select(v => v?.Trim() ?? "").Where(v => v.Length > 0).ToList() ?? [];
}

/// <summary>Yalnızca http ve https adresleri. "javascript:" gibi adresler siteye giremez.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class WebUrlAttribute() : ValidationAttribute("Bağlantı https:// ile başlamalı.")
{
    public override bool IsValid(object? value) =>
        value is not string text || string.IsNullOrWhiteSpace(text) ||
        (Uri.TryCreate(text.Trim(), UriKind.Absolute, out var uri)
            && uri.Scheme is "http" or "https" && uri.Host.Contains('.'));
}

[AttributeUsage(AttributeTargets.Property)]
public sealed class MailAddressAttribute() : ValidationAttribute("Geçerli bir e-posta yazın.")
{
    public override bool IsValid(object? value) =>
        value is not string text || string.IsNullOrWhiteSpace(text) ||
        (System.Net.Mail.MailAddress.TryCreate(text.Trim(), out var mail)
            && mail.Address == text.Trim() && mail.Host.Contains('.') && !text.Any(char.IsControl));
}

/// <summary>Listede en az bir öğe olmalı.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotEmptyListAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is IList { Count: > 0 };
}

/// <summary>Öğe sayısı ve öğe uzunluğu sınırı.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ListLimitsAttribute(int maxItems, int maxLength) : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is not IEnumerable<string> items) return ValidationResult.Success;
        var list = items.ToList();
        var message = list.Count > maxItems ? $"En fazla {maxItems} öğe yazın."
            : list.Any(x => x?.Length > maxLength) ? $"Her öğe en fazla {maxLength} karakter olabilir."
            : null;
        return message is null ? ValidationResult.Success : new ValidationResult(message, [context.MemberName!]);
    }
}
