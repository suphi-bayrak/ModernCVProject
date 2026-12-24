using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Data;

namespace ModernCVProject.Tests;

public sealed class UpdateCareerGoalsTests(AppFixture app)
{
    private const string OldLine =
        "- Hedeflediği pozisyonlar: Yazılım Mimarı, Yazılım Uzmanı, Yazılım Mühendisi, Backend Developer, Full Stack Developer. " +
        "Bunlar hedeftir, geçmişte Yazılım Mimarı unvanıyla çalışmadı.";

    private const string NewLines =
        "- Hedeflediği pozisyonlar: Senior Backend Developer (.NET), Yazılım Mimarı. Full Stack rollere de açık.\n" +
        "- Bu hedefleri destekleyen deneyim: 12 yılı aşkın backend geliştirme; Radarımda'da CTO olarak teknoloji yığınını seçti ve mimari kararları aldı.";

    [Fact]
    public async Task Eski_hedef_satiri_yenilenir_ve_yeni_kurulumla_ayni_metin_olusur()
    {
        await using var stream = typeof(AppDbContext).Assembly.GetManifestResourceStream("ModernCVProject.Infrastructure.Seed.assistant-cv.md")!;
        using var reader = new StreamReader(stream);
        var seed = (await reader.ReadToEndAsync(TestContext.Current.CancellationToken)).ReplaceLineEndings("\n").Trim();
        Assert.Contains(NewLines, seed);

        Assert.Equal(seed, await MigrateAsync(seed.Replace(NewLines, OldLine)));
    }

    [Theory]
    [InlineData("### Kariyer hedefi\n- Hedeflediği pozisyonlar: panelde yazdığım metin.")]
    [InlineData("- Hedeflediği pozisyonlar: Yazılım Mimarı, Yazılım Uzmanı.")]
    public async Task Panelde_degisen_metne_dokunulmaz(string knowledge) => Assert.Equal(knowledge, await MigrateAsync(knowledge));

    /// <summary>Verilen metinle eski sürümde bir veritabanı kurar, yükseltir ve metnin son hâlini döndürür.</summary>
    private async Task<string> MigrateAsync(string knowledge)
    {
        var ct = TestContext.Current.CancellationToken;
        var connection = new SqlConnectionStringBuilder(app.SqlServer) { InitialCatalog = $"ModernCVProject_Test_{Guid.NewGuid():N}" }.ConnectionString;
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options);
        try
        {
            var migrations = db.Database.GetMigrations().ToList();
            var before = migrations[migrations.FindIndex(m => m.EndsWith("_UpdateCareerGoals", StringComparison.Ordinal)) - 1];
            await db.GetService<IMigrator>().MigrateAsync(before, cancellationToken: ct);
            db.Add(new AssistantSettings { Knowledge = knowledge });
            await db.SaveChangesAsync(ct);

            await db.Database.MigrateAsync(ct);

            return await db.AssistantSettings.Select(s => s.Knowledge).SingleAsync(ct);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync(CancellationToken.None);
        }
    }
}
