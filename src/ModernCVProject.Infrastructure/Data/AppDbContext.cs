using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ModernCVProject.Application.Common;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Identity;

namespace ModernCVProject.Infrastructure.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<int>, int>(options), IAppDbContext, IDataProtectionKeyContext
{
    /// <summary>Aramada ve sıralamada Türkçe harf kuralları geçerli, büyük küçük harf ayrımı yoktur.</summary>
    internal const string TurkishCollation = "Turkish_100_CI_AS";

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Experience> Experiences => Set<Experience>();
    public DbSet<SkillGroup> SkillGroups => Set<SkillGroup>();
    public DbSet<Education> Educations => Set<Education>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<SiteSettings> SiteSettings => Set<SiteSettings>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<VisitDay> VisitDays => Set<VisitDay>();
    public DbSet<AssistantSettings> AssistantSettings => Set<AssistantSettings>();
    public DbSet<AssistantQuestion> AssistantQuestions => Set<AssistantQuestion>();
    public DbSet<AssistantUsageDay> AssistantUsageDays => Set<AssistantUsageDay>();

    /// <summary>Oturum çerezlerinin şifreleme anahtarları. Veritabanında durduğu için yeniden başlatma oturumları kapatmaz.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
        builder.Properties<DateTime>().HaveConversion<UtcConverter>().HavePrecision(3);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    private sealed class UtcConverter() : ValueConverter<DateTime, DateTime>(
        v => v, v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
}
