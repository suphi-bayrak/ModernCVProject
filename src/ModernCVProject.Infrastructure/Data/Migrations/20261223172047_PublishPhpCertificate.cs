using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModernCVProject.Infrastructure.Data.Migrations;

/// <summary>İlk içerikte taslak olan PHP Programlama sertifikasını yayına alır. Şema değişmez, metinlere dokunulmaz.</summary>
public partial class _20261223172047_PublishPhpCertificate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            "UPDATE [Educations] SET [Status] = N'Published', [UpdatedAt] = SYSUTCDATETIME() " +
            "WHERE [Status] = N'Draft' AND [DeletedAt] IS NULL AND [Type] = N'Certificate' AND [Year] = 2011 AND [Name_Tr] = N'PHP Programlama'");
    }

    /// <summary>Yayından kaldırma panelden yapılır, geri alınacak bir şema değişikliği yoktur.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
