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
        await db.Database.MigrateAsync(ct);

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        foreach (var name in Enum.GetNames<UserRole>())
            if (!await roles.RoleExistsAsync(name)) await roles.CreateAsync(new IdentityRole<int>(name));

        if (await db.SiteSettings.AnyAsync(ct)) return;
        await using var stream = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream("ModernCVProject.Infrastructure.Seed.seed.json")!;
        var seed = await JsonSerializer.DeserializeAsync<SeedData>(stream, Json, ct) ?? throw new InvalidOperationException("Seed okunamadı.");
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

    private sealed record SeedData(
        SiteSettings Settings, List<Project> Projects, List<Experience> Experiences,
        List<SkillGroup> SkillGroups, List<Education> Educations);
}
