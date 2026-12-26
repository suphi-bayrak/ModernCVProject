using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ModernCVProject.Domain;

namespace ModernCVProject.Infrastructure.Data;

public static class DatabaseInitializer
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    /// <summary>Bekleyen migration'ları uygular, rolleri ve boş veritabanında ilk içeriği ekler.</summary>
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
        // Barındırma siteyi boşta kaldıkça kapatıyor. Yapılacak iş yoksa yeniden açılış tek bir denetimle geçer.
        if (pending.Count == 0 && await IsReadyAsync(db, ct)) return;
        var addsArabic = pending.Any(m => m.EndsWith("_AddArabic", StringComparison.Ordinal));
        await db.Database.MigrateAsync(ct);

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        foreach (var name in Enum.GetNames<UserRole>())
            if (!await roles.RoleExistsAsync(name)) await roles.CreateAsync(new IdentityRole<int>(name));

        await AddAssistantAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>(), ct);

        var hasContent = await db.SiteSettings.AnyAsync(ct);
        if (hasContent && !addsArabic) return;
        await using var stream = Seed("seed.json");
        var seed = await JsonSerializer.DeserializeAsync<SeedData>(stream, Json, ct) ?? throw new InvalidOperationException("Seed okunamadı.");
        if (hasContent)
        {
            await AddArabicAsync(db, seed, ct);
            return;
        }

        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
        foreach (var item in seed.Projects.Cast<ContentEntity>().Concat(seed.Experiences).Concat(seed.SkillGroups).Concat(seed.Educations))
            item.CreatedAt = item.UpdatedAt = now;
        seed.Settings.UpdatedAt = now;

        db.AddRange(seed.Projects);
        db.AddRange(seed.Experiences);
        db.AddRange(seed.SkillGroups);
        db.AddRange(seed.Educations);
        db.Add(seed.Settings);
        await db.SaveChangesAsync(ct); // tek işlem: ya hepsi eklenir ya hiçbiri
    }

    private static Task<bool> IsReadyAsync(AppDbContext db, CancellationToken ct)
    {
        var roles = Enum.GetNames<UserRole>().Length;
        return db.SiteSettings.AnyAsync(s => db.AssistantSettings.Any() && db.Roles.Count() >= roles, ct);
    }

    /// <summary>Asistanın ilk ayarları, hazır soruları ve CV bilgisi. Asistandan önce kurulmuş veritabanına da eklenir.</summary>
    private static async Task AddAssistantAsync(AppDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (await db.AssistantSettings.AnyAsync(ct)) return;
        await using var questions = Seed("assistant.json");
        using var knowledge = new StreamReader(Seed("assistant-cv.md"));
        db.AssistantQuestions.AddRange((await JsonSerializer.DeserializeAsync<List<LocalizedText>>(questions, Json, ct))!
            .Select((text, i) => new AssistantQuestion { Text = text, SortOrder = i }));
        db.AssistantSettings.Add(new AssistantSettings
        {
            IsEnabled = true, DailyQuestionLimit = 200, MonthlyTokenLimit = 10_000_000,
            Knowledge = (await knowledge.ReadToEndAsync(ct)).ReplaceLineEndings("\n").Trim(), UpdatedAt = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync(ct);
    }

    private static Stream Seed(string file) =>
        typeof(DatabaseInitializer).Assembly.GetManifestResourceStream("ModernCVProject.Infrastructure.Seed." + file)!;

    /// <summary>
    /// Arapçadan önce kurulmuş veritabanı: Türkçesi ilk içerikle aynı kalmış metinlerin Arapçasını ekler.
    /// Panelden değiştirilmiş metinlere ve diğer dillere dokunmaz.
    /// </summary>
    private static async Task AddArabicAsync(AppDbContext db, SeedData seed, CancellationToken ct)
    {
        var arabic = new Dictionary<string, string>();
        foreach (var text in TextsOf(seed)) arabic.TryAdd(text.Tr, text.Ar);

        var current = new SeedData(
            await db.SiteSettings.SingleAsync(ct),
            await db.Projects.IgnoreQueryFilters().Include(p => p.Highlights).Include(p => p.Metrics).AsSplitQuery().ToListAsync(ct),
            await db.Experiences.IgnoreQueryFilters().ToListAsync(ct),
            await db.SkillGroups.IgnoreQueryFilters().ToListAsync(ct),
            await db.Educations.IgnoreQueryFilters().ToListAsync(ct));
        foreach (var text in TextsOf(current))
            if (text.Ar == "" && arabic.TryGetValue(text.Tr, out var translation)) text.Ar = translation;

        // Panel, rakam ve madde listelerinde ya hepsinin ya hiçbirinin çevrilmiş olmasını bekler
        foreach (var project in current.Projects)
        {
            if (project.Highlights.Any(h => h.Text.Ar == "")) project.Highlights.ForEach(h => h.Text.Ar = "");
            if (project.Metrics.Any(m => m.Value.Ar == "" || m.Label.Ar == "")) project.Metrics.ForEach(m => m.Value.Ar = m.Label.Ar = "");
        }
        await db.SaveChangesAsync(ct);
    }

    private static IEnumerable<LocalizedText> TextsOf(SeedData data) =>
    [
        data.Settings.Role, data.Settings.Headline, data.Settings.Lead, data.Settings.Slogan, data.Settings.Motto,
        .. data.Projects.SelectMany(p => (LocalizedText[])
            [p.Name, p.Role, p.Summary, .. p.Highlights.Select(h => h.Text), .. p.Metrics.SelectMany(m => (LocalizedText[])[m.Value, m.Label])]),
        .. data.Experiences.SelectMany(x => (LocalizedText[])[x.Title, x.Company, x.Place, x.Description]),
        .. data.SkillGroups.Select(g => g.Name),
        .. data.Educations.SelectMany(x => (LocalizedText[])[x.Name, x.Organization]),
    ];

    private sealed record SeedData(
        SiteSettings Settings, List<Project> Projects, List<Experience> Experiences,
        List<SkillGroup> SkillGroups, List<Education> Educations);
}
