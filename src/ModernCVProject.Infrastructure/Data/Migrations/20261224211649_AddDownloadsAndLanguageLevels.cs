using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModernCVProject.Infrastructure.Data.Migrations;

/// <summary>
/// Dillerin seviyelerini sadeleştirir, Radarımda projesine indirme sayısını ekler ve ikisini asistanın
/// "Ek CV bilgileri" metnine de yazar. Şema değişmez. Panelden değiştirilmiş metinlere dokunulmaz.
/// </summary>
public partial class _20261224211649_AddDownloadsAndLanguageLevels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        RenameLanguage(migrationBuilder, ("Arapça (anadil)", "Arabic (native)", "العربية (اللغة الأم)"), ("Arapça", "Arabic", "العربية"));
        RenameLanguage(migrationBuilder, ("Türkçe (çok iyi)", "Turkish (very good)", "التركية (جيد جدًا)"), ("Türkçe", "Turkish", "التركية"));
        RenameLanguage(migrationBuilder, ("İngilizce (iyi)", "English (good)", "الإنجليزية (جيد)"), ("İngilizce (B2)", "English (B2)", "الإنجليزية (B2)"));

        // Panel en fazla dört rakam ve ya hepsi ya hiçbiri çevrilmiş liste kabul eder
        migrationBuilder.Sql(
            """
            DECLARE @project int = (
                SELECT MIN(p.[Id]) FROM [Projects] p
                WHERE p.[Name_Tr] = N'Radarımda' AND p.[DeletedAt] IS NULL
                    AND EXISTS (SELECT 1 FROM [ProjectMetrics] m WHERE m.[ProjectId] = p.[Id] AND m.[Value_Tr] = N'11.000+' AND m.[Label_Tr] = N'kullanıcı')
                    AND NOT EXISTS (SELECT 1 FROM [ProjectMetrics] m WHERE m.[ProjectId] = p.[Id] AND m.[Label_Tr] LIKE N'%indirme%')
                    AND (SELECT COUNT(*) FROM [ProjectMetrics] m WHERE m.[ProjectId] = p.[Id]) < 4);
            IF @project IS NOT NULL
            BEGIN
                DECLARE @en bit = CASE WHEN EXISTS (SELECT 1 FROM [ProjectMetrics] WHERE [ProjectId] = @project AND [Value_En] = N'') THEN 0 ELSE 1 END;
                DECLARE @ar bit = CASE WHEN EXISTS (SELECT 1 FROM [ProjectMetrics] WHERE [ProjectId] = @project AND [Value_Ar] = N'') THEN 0 ELSE 1 END;
                UPDATE [ProjectMetrics] SET [SortOrder] = [SortOrder] + 1 WHERE [ProjectId] = @project;
                INSERT INTO [ProjectMetrics] ([ProjectId], [SortOrder], [Value_Tr], [Label_Tr], [Value_En], [Label_En], [Value_Ar], [Label_Ar])
                VALUES (@project, 0, N'50.000+', N'indirme',
                    CASE @en WHEN 1 THEN N'50,000+' ELSE N'' END, CASE @en WHEN 1 THEN N'downloads' ELSE N'' END,
                    CASE @ar WHEN 1 THEN N'50,000+' ELSE N'' END, CASE @ar WHEN 1 THEN N'تنزيل' ELSE N'' END);
                UPDATE [Projects] SET [UpdatedAt] = SYSUTCDATETIME() WHERE [Id] = @project;
            END
            """);

        ReplaceKnowledge(migrationBuilder, "pazaryeri. 11.000'den fazla kullanıcı,", "pazaryeri. 50.000'den fazla indirme, 11.000'den fazla kullanıcı,");
        ReplaceKnowledge(migrationBuilder, "- Diller: Arapça (anadil), Türkçe (çok iyi), İngilizce (iyi).", "- Diller: Arapça, Türkçe, İngilizce (B2).");
    }

    /// <summary>Metinler panelden düzenlenir, geri alınacak bir şema değişikliği yoktur.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }

    /// <summary>Boş çeviri değişiklik sayılmaz.</summary>
    private static void RenameLanguage(MigrationBuilder migrationBuilder, (string Tr, string En, string Ar) old, (string Tr, string En, string Ar) name) =>
        migrationBuilder.Sql(
            $"UPDATE [Educations] SET [Name_Tr] = {Text(name.Tr)}, [Name_En] = {Text(name.En)}, [Name_Ar] = {Text(name.Ar)}, [UpdatedAt] = SYSUTCDATETIME() " +
            $"WHERE [Type] = N'Language' AND [DeletedAt] IS NULL AND [Name_Tr] = {Text(old.Tr)} " +
            $"AND [Name_En] IN (N'', {Text(old.En)}) AND [Name_Ar] IN (N'', {Text(old.Ar)})");

    private static void ReplaceKnowledge(MigrationBuilder migrationBuilder, string old, string text) =>
        migrationBuilder.Sql(
            $"UPDATE [AssistantSettings] SET [Knowledge] = REPLACE([Knowledge] COLLATE Latin1_General_BIN2, {Text(old)}, {Text(text)}), [UpdatedAt] = SYSUTCDATETIME() " +
            $"WHERE CHARINDEX({Text(old)}, [Knowledge] COLLATE Latin1_General_BIN2) > 0");

    private static string Text(string value) => $"N'{value.Replace("'", "''")}'";
}
