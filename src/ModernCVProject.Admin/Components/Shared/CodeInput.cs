using System.ComponentModel.DataAnnotations;

namespace ModernCVProject.Admin.Components.Shared;

/// <summary>Doğrulama veya kurtarma kodu yazılan formların modeli.</summary>
public sealed class CodeInput
{
    [Required(ErrorMessage = "Kodu yazın."), StringLength(40, ErrorMessage = "Kod çok uzun.")]
    public string Code { get; set; } = "";
}
