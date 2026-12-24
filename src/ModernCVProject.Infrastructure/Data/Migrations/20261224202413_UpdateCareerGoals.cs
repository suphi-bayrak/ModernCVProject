using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModernCVProject.Infrastructure.Data.Migrations;

/// <summary>
/// Asistanın "Ek CV bilgileri" metnindeki ilk kariyer hedefi satırını yenisiyle değiştirir. Şema değişmez.
/// Satır panelden değiştirilmişse metne dokunulmaz.
/// </summary>
public partial class _20261224202413_UpdateCareerGoals : Migration
{
    private const string Old =
        "- Hedeflediği pozisyonlar: Yazılım Mimarı, Yazılım Uzmanı, Yazılım Mühendisi, Backend Developer, Full Stack Developer. " +
        "Bunlar hedeftir, geçmişte Yazılım Mimarı unvanıyla çalışmadı.";

    private const string NewGoals = "- Hedeflediği pozisyonlar: Senior Backend Developer (.NET), Yazılım Mimarı. Full Stack rollere de açık.";

    private const string NewExperience =
        "- Bu hedefleri destekleyen deneyim: 12 yılı aşkın backend geliştirme; " +
        "Radarımda''da CTO olarak teknoloji yığınını seçti ve mimari kararları aldı.";

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            $"UPDATE [AssistantSettings] SET [Knowledge] = REPLACE([Knowledge] COLLATE Latin1_General_BIN2, N'{Old}', N'{NewGoals}' + NCHAR(10) + N'{NewExperience}'), " +
            "[UpdatedAt] = SYSUTCDATETIME() " +
            $"WHERE CHARINDEX(N'{Old}', [Knowledge] COLLATE Latin1_General_BIN2) > 0");
    }

    /// <summary>Metin panelden düzenlenir, geri alınacak bir şema değişikliği yoktur.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
