using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Data;

namespace ModernCVProject.Tests;

public sealed class AddDownloadsAndLanguageLevelsTests(AppFixture app)
{
    private const string OldKnowledge = "Mobil pazaryeri. 11.000'den fazla kullanıcı, 18.000'den fazla ilan.\n- Diller: Arapça (anadil), Türkçe (çok iyi), İngilizce (iyi).";
    private const string NewKnowledge = "Mobil pazaryeri. 50.000'den fazla indirme, 11.000'den fazla kullanıcı, 18.000'den fazla ilan.\n- Diller: Arapça, Türkçe, İngilizce (B2).";

    [Fact]
    public async Task Eski_veritabaninda_diller_ve_indirme_sayisi_yenilenir()
    {
        var (project, languages, knowledge) = await MigrateAsync(
            [Metric("11.000+", "kullanıcı", "11,000+", "users", ""), Metric("100+", "sipariş", "100+", "orders", "")],
            [LocalizedText.Of("Arapça (anadil)", "Arabic (native)", "العربية (اللغة الأم)"), LocalizedText.Of("İngilizce (iyi)", "English (good)", "")],
            OldKnowledge);

        Assert.Equal(["50.000+ indirme", "11.000+ kullanıcı", "100+ sipariş"], project.Metrics.OrderBy(m => m.SortOrder).Select(m => $"{m.Value.Tr} {m.Label.Tr}"));
        Assert.Equal(["50,000+", "11,000+", "100+"], project.Metrics.OrderBy(m => m.SortOrder).Select(m => m.Value.En));
        Assert.All(project.Metrics, m => Assert.Equal("", m.Value.Ar)); // Arapçası hiç yazılmamış liste yarım kalmaz
        Assert.Equal(["Arapça", "İngilizce (B2)"], languages.Select(x => x.Tr));
        Assert.Equal(["العربية", "الإنجليزية (B2)"], languages.Select(x => x.Ar));
        Assert.Equal(NewKnowledge, knowledge);
    }

    [Fact]
    public async Task Panelde_degisen_metinlere_dokunulmaz()
    {
        var (project, languages, knowledge) = await MigrateAsync(
            [Metric("50.000+", "indirme", "", "", ""), Metric("11.000+", "kullanıcı", "", "", "")],
            [LocalizedText.Of("İngilizce (C1)", "English (C1)", ""), LocalizedText.Of("Türkçe (çok iyi)", "Turkish, fluent", "")],
            "- Diller: panelde yazdığım metin.");

        Assert.Equal(2, project.Metrics.Count);
        Assert.Equal(["İngilizce (C1)", "Türkçe (çok iyi)"], languages.Select(x => x.Tr));
        Assert.Equal("- Diller: panelde yazdığım metin.", knowledge);
    }

    private static ProjectMetric Metric(string tr, string labelTr, string en, string labelEn, string ar) =>
        new() { Value = LocalizedText.Of(tr, en, ar), Label = LocalizedText.Of(labelTr, labelEn, ar) };

    /// <summary>Verilen içerikle eski sürümde bir veritabanı kurar, yükseltir ve son hâlini döndürür.</summary>
    private async Task<(Project Project, List<LocalizedText> Languages, string Knowledge)> MigrateAsync(
        List<ProjectMetric> metrics, LocalizedText[] languages, string knowledge)
    {
        var ct = TestContext.Current.CancellationToken;
        var connection = new SqlConnectionStringBuilder(app.SqlServer) { InitialCatalog = $"ModernCVProject_Test_{Guid.NewGuid():N}" }.ConnectionString;
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options);
        try
        {
            var migrations = db.Database.GetMigrations().ToList();
            var before = migrations[migrations.FindIndex(m => m.EndsWith("_AddDownloadsAndLanguageLevels", StringComparison.Ordinal)) - 1];
            await db.GetService<IMigrator>().MigrateAsync(before, cancellationToken: ct);
            for (var i = 0; i < metrics.Count; i++) metrics[i].SortOrder = i;
            db.Add(new Project { Name = LocalizedText.Of("Radarımda", "Radarımda", "Radarımda"), StartDate = new DateOnly(2025, 3, 1), Metrics = metrics });
            foreach (var name in languages)
            {
                db.Add(new Education { Name = name, Type = EducationType.Language });
                await db.SaveChangesAsync(ct); // sıra belli olsun
            }
            db.Add(new AssistantSettings { Knowledge = knowledge });
            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();

            await db.Database.MigrateAsync(ct);

            return (await db.Projects.Include(p => p.Metrics).SingleAsync(ct),
                await db.Educations.OrderBy(e => e.Id).Select(e => e.Name).ToListAsync(ct),
                await db.AssistantSettings.Select(s => s.Knowledge).SingleAsync(ct));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync(CancellationToken.None);
        }
    }
}
