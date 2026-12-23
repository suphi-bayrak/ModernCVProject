using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Data;

namespace ModernCVProject.Tests;

public sealed class PublishDraftsTests(AppFixture app)
{
    [Fact]
    public async Task Eski_veritabaninda_taslaklar_yayina_alinir_panelde_degisen_metinler_korunur()
    {
        var ct = TestContext.Current.CancellationToken;
        var connection = new SqlConnectionStringBuilder(app.SqlServer) { InitialCatalog = $"ModernCVProject_Test_{Guid.NewGuid():N}" }.ConnectionString;
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options);
        try
        {
            var migrations = db.Database.GetMigrations().ToList();
            var before = migrations[migrations.FindIndex(m => m.EndsWith("_PublishDrafts", StringComparison.Ordinal)) - 1];
            await db.GetService<IMigrator>().MigrateAsync(before, cancellationToken: ct);

            Project Draft(string name, int year, int month, string summary, DateTime? deletedAt = null) => new()
            {
                Name = LocalizedText.Of(name, name, name), Summary = LocalizedText.Of(summary, "", ""),
                Status = PublishStatus.Draft, StartDate = new DateOnly(year, month, 1), DeletedAt = deletedAt,
            };
            db.AddRange(
                Draft("Khair Organizasyonu Projesi", 2015, 9, "Yetim kuruluşu için web uygulaması."),
                Draft("İris Tanıma", 2011, 9, "Panelde yazdığım açıklama"),
                Draft("Wasset Al-ghad", 2015, 1, "Silinmiş", DateTime.UtcNow),
                Draft("Kendi taslağım", 2020, 1, "Henüz hazır değil"));
            db.Add(new Experience
            {
                Title = LocalizedText.Of("PHP Developer", "PHP Developer", ""), Company = LocalizedText.Of("ALYAAN YAZILIM", "Alyaan Software", ""),
                Place = LocalizedText.Of("Halep", "Aleppo", ""), Description = LocalizedText.Of("Açıklama", "", ""),
                Status = PublishStatus.Draft, StartDate = new DateOnly(2011, 1, 1),
            });
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();

            await db.Database.MigrateAsync(ct);

            var projects = await db.Projects.IgnoreQueryFilters().ToDictionaryAsync(p => p.Name.Tr, ct);
            Assert.Equal(PublishStatus.Published, projects["Khair Organizasyonu Projesi"].Status);
            Assert.Equal("NBS Venture", projects["Khair Organizasyonu Projesi"].Role.Tr);
            Assert.Equal(PublishStatus.Published, projects["İris Tanıma"].Status);
            Assert.Equal("Panelde yazdığım açıklama", projects["İris Tanıma"].Summary.Tr);
            Assert.Equal("", projects["İris Tanıma"].Summary.En); // yarısı eski, yarısı yeni metin oluşmaz
            Assert.Equal(PublishStatus.Draft, projects["Wasset Al-ghad"].Status);
            Assert.Equal(PublishStatus.Draft, projects["Kendi taslağım"].Status);

            var experience = await db.Experiences.SingleAsync(ct);
            Assert.Equal(PublishStatus.Published, experience.Status);
            Assert.Equal("PHP Developer (yarı zamanlı)", experience.Title.Tr);
            Assert.Equal("PHP Developer (دوام جزئي)", experience.Title.Ar);
            Assert.Equal("ALYAAN YAZILIM", experience.Company.Tr); // harf büyüklüğü de bir değişikliktir
        }
        finally
        {
            await db.Database.EnsureDeletedAsync(CancellationToken.None);
        }
    }
}
