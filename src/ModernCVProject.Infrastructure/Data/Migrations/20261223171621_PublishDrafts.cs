using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModernCVProject.Infrastructure.Data.Migrations;

/// <summary>
/// İlk içerikte taslak olan projeleri ve deneyimleri CV'ye göre düzenleyip yayına alır. Şema değişmez.
/// Panelden değiştirilmiş metinler, silinmiş kayıtlar ve sonradan eklenen taslaklar olduğu gibi kalır.
/// </summary>
public partial class _20261223171621_PublishDrafts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        Publish(migrationBuilder, "Projects", "Name", "Bursalı Perde & Moon House", "2019-02-01",
            new Change("Summary", ("WordPress ve WooCommerce ile e-ticaret siteleri.", "E-commerce websites with WordPress and WooCommerce.", "مواقع تجارة إلكترونية باستخدام WordPress و WooCommerce."),
                ("WordPress, WooCommerce, PHP ve MySQL ile e-ticaret siteleri.", "E-commerce websites with WordPress, WooCommerce, PHP and MySQL.", "مواقع تجارة إلكترونية باستخدام WordPress و WooCommerce و PHP و MySQL.")));
        Publish(migrationBuilder, "Projects", "Name", "Khair Organizasyonu Projesi", "2015-09-01",
            new Change("Role", ("", "", ""),
                ("NBS Venture", "NBS Venture", "NBS Venture")));
        Publish(migrationBuilder, "Projects", "Name", "Yetim Bakımı Projesi", "2015-02-01",
            new Change("Role", ("", "", ""),
                ("NBS Venture", "NBS Venture", "NBS Venture")));
        Publish(migrationBuilder, "Projects", "Name", "Wasset Al-ghad", "2015-01-01");
        Publish(migrationBuilder, "Projects", "Name", "İris Tanıma", "2011-09-01",
            new Change("Role", ("", "", ""),
                ("Halep Üniversitesi", "Aleppo University", "جامعة حلب")),
            new Change("Summary", ("Göz görüntüsünden kimlik doğrulayan bitirme projesi.", "Graduation project that verifies identity from eye images.", "مشروع تخرّج يتحقق من الهوية من صورة العين."),
                ("Göz görüntüsünden iris desenlerini çıkarıp veritabanıyla karşılaştırarak kimlik doğrulayan bitirme projesi. Dokuz ayda geliştirildi, notu %88.", "Graduation project that verifies identity by extracting iris patterns from eye images and matching them against a database. Built in nine months, grade 88%.", "مشروع تخرّج يتحقق من الهوية باستخراج أنماط القزحية من صور العين ومطابقتها مع قاعدة بيانات. استغرق تطويره تسعة أشهر، والدرجة 88%.")));
        Publish(migrationBuilder, "Projects", "Name", "Öğrenci Not Otomasyonu", "2011-01-01",
            new Change("Role", ("", "", ""),
                ("Halep Üniversitesi", "Aleppo University", "جامعة حلب")));
        Publish(migrationBuilder, "Projects", "Name", "AUC Derleyici", "2010-01-01",
            new Change("Role", ("", "", ""),
                ("Halep Üniversitesi", "Aleppo University", "جامعة حلب")));
        Publish(migrationBuilder, "Experiences", "Title", "İdari İşler Memuru", "2013-10-01",
            new Change("Place", ("Halep", "Aleppo", "حلب"),
                ("Halep, Suriye", "Aleppo, Syria", "حلب، سوريا")));
        Publish(migrationBuilder, "Experiences", "Title", "Junior .NET Developer", "2013-01-01",
            new Change("Company", ("New Town", "", "New Town"),
                ("New Town Alışveriş Merkezi", "New Town Shopping Mall", "New Town Shopping Mall")),
            new Change("Place", ("Halep", "Aleppo", "حلب"),
                ("Halep, Suriye", "Aleppo, Syria", "حلب، سوريا")));
        Publish(migrationBuilder, "Experiences", "Title", "PHP Developer", "2011-01-01",
            new Change("Title", ("PHP Developer", "PHP Developer", "PHP Developer"),
                ("PHP Developer (yarı zamanlı)", "PHP Developer (part-time)", "PHP Developer (دوام جزئي)")),
            new Change("Company", ("Alyaan Yazılım", "Alyaan Software", "Alyaan Yazılım"),
                ("Alyaan Yazılım", "Alyaan Software", "Alyaan Software")),
            new Change("Place", ("Halep", "Aleppo", "حلب"),
                ("Halep, Suriye", "Aleppo, Syria", "حلب، سوريا")));
    }

    /// <summary>Yayından kaldırma panelden yapılır, geri alınacak bir şema değişikliği yoktur.</summary>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }

    private sealed record Change(string Field, (string Tr, string En, string Ar) Old, (string Tr, string En, string Ar) New);

    /// <summary>Metin ancak üç dilde de ilk içerikle aynıysa değişir. Arapçasının boş olması değişiklik sayılmaz.</summary>
    private static void Publish(MigrationBuilder migrationBuilder, string table, string titleField, string title, string startDate, params Change[] changes)
    {
        var sets = changes.SelectMany(c =>
        {
            var untouched = $"{Same(c.Field + "_Tr", c.Old.Tr)} AND {Same(c.Field + "_En", c.Old.En)} AND ({Same(c.Field + "_Ar", c.Old.Ar)} OR [{c.Field}_Ar] = N'')";
            return new[] { ("Tr", c.New.Tr), ("En", c.New.En), ("Ar", c.New.Ar) }
                .Select(x => $", [{c.Field}_{x.Item1}] = CASE WHEN {untouched} THEN {Text(x.Item2)} ELSE [{c.Field}_{x.Item1}] END");
        });
        migrationBuilder.Sql(
            $"UPDATE [{table}] SET [Status] = N'Published', [UpdatedAt] = SYSUTCDATETIME(){string.Concat(sets)} " +
            $"WHERE [Status] = N'Draft' AND [DeletedAt] IS NULL AND [StartDate] = '{startDate}' AND {Same(titleField + "_Tr", title)}");
    }

    /// <summary>Büyük küçük harf farkı da panelde yapılmış bir değişiklik sayılır.</summary>
    private static string Same(string column, string value) => $"[{column}] = {Text(value)} COLLATE Latin1_General_BIN2";

    private static string Text(string value) => $"N'{value.Replace("'", "''")}'";
}
