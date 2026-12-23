using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Identity;

namespace ModernCVProject.Infrastructure.Data;

internal static class ConfigurationExtensions
{
    public static void Localized<T>(this EntityTypeBuilder<T> builder, Expression<Func<T, LocalizedText?>> property, int maxLength)
        where T : class =>
        builder.ComplexProperty(property, text =>
        {
            text.IsRequired();
            text.Property(x => x.Tr).HasMaxLength(maxLength).UseCollation(AppDbContext.TurkishCollation);
            text.Property(x => x.En).HasMaxLength(maxLength).UseCollation(AppDbContext.TurkishCollation);
            text.Property(x => x.Ar).HasMaxLength(maxLength).UseCollation(AppDbContext.TurkishCollation);
        });

    public static PropertyBuilder<string> Text<T>(this EntityTypeBuilder<T> builder, Expression<Func<T, string>> property, int maxLength)
        where T : class =>
        builder.Property(property).HasMaxLength(maxLength).UseCollation(AppDbContext.TurkishCollation);

    public static PropertyBuilder<TEnum> EnumName<T, TEnum>(this EntityTypeBuilder<T> builder, Expression<Func<T, TEnum>> property)
        where T : class where TEnum : struct, Enum =>
        builder.Property(property).HasConversion<string>().HasMaxLength(20);

    public static void Content<T>(this EntityTypeBuilder<T> builder) where T : ContentEntity
    {
        builder.HasQueryFilter(x => x.DeletedAt == null);
        builder.HasIndex(x => x.DeletedAt);
    }
}

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.Content();
        builder.Localized(p => p.Name, 150);
        builder.Localized(p => p.Role, 200);
        builder.Localized(p => p.Summary, 1000);
        builder.EnumName(p => p.Category);
        builder.EnumName(p => p.Status);
        builder.Property(p => p.Url).HasMaxLength(500);
        builder.HasIndex(p => new { p.Status, p.SortOrder });
        builder.HasMany(p => p.Technologies).WithOne().HasForeignKey(t => t.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(p => p.Highlights).WithOne().HasForeignKey(h => h.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(p => p.Metrics).WithOne().HasForeignKey(m => m.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ProjectTechnologyConfiguration : IEntityTypeConfiguration<ProjectTechnology>
{
    public void Configure(EntityTypeBuilder<ProjectTechnology> builder)
    {
        builder.ToTable("ProjectTechnologies");
        builder.Text(t => t.Name, 60);
    }
}

internal sealed class ProjectHighlightConfiguration : IEntityTypeConfiguration<ProjectHighlight>
{
    public void Configure(EntityTypeBuilder<ProjectHighlight> builder)
    {
        builder.ToTable("ProjectHighlights");
        builder.Localized(h => h.Text, 300);
    }
}

internal sealed class ProjectMetricConfiguration : IEntityTypeConfiguration<ProjectMetric>
{
    public void Configure(EntityTypeBuilder<ProjectMetric> builder)
    {
        builder.ToTable("ProjectMetrics");
        builder.Localized(m => m.Value, 100);
        builder.Localized(m => m.Label, 100);
    }
}

internal sealed class ExperienceConfiguration : IEntityTypeConfiguration<Experience>
{
    public void Configure(EntityTypeBuilder<Experience> builder)
    {
        builder.Content();
        builder.Localized(x => x.Title, 150);
        builder.Localized(x => x.Company, 150);
        builder.Localized(x => x.Place, 150);
        builder.Localized(x => x.Description, 1000);
        builder.EnumName(x => x.Status);
        builder.HasIndex(x => new { x.Status, x.StartDate });
    }
}

internal sealed class SkillGroupConfiguration : IEntityTypeConfiguration<SkillGroup>
{
    public void Configure(EntityTypeBuilder<SkillGroup> builder)
    {
        builder.Content();
        builder.Localized(g => g.Name, 100);
        builder.EnumName(g => g.Level);
        builder.HasIndex(g => g.SortOrder);
        builder.HasMany(g => g.Skills).WithOne().HasForeignKey(s => s.SkillGroupId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.ToTable("Skills");
        builder.Text(s => s.Name, 60);
    }
}

internal sealed class EducationConfiguration : IEntityTypeConfiguration<Education>
{
    public void Configure(EntityTypeBuilder<Education> builder)
    {
        builder.Content();
        builder.Localized(x => x.Name, 200);
        builder.Localized(x => x.Organization, 200);
        builder.EnumName(x => x.Type);
        builder.EnumName(x => x.Status);
        builder.Property(x => x.Url).HasMaxLength(500);
        builder.HasIndex(x => new { x.Status, x.Type });
    }
}

internal sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.Content();
        builder.Text(m => m.Name, 100);
        builder.Text(m => m.Email, 254);
        builder.Text(m => m.Subject, 150);
        builder.Text(m => m.Body, 4000);
        builder.Property(m => m.Language).HasMaxLength(2);
        builder.EnumName(m => m.Status);
        builder.HasIndex(m => new { m.Status, m.CreatedAt });
        builder.HasMany(m => m.Replies).WithOne().HasForeignKey(r => r.MessageId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class MessageReplyConfiguration : IEntityTypeConfiguration<MessageReply>
{
    public void Configure(EntityTypeBuilder<MessageReply> builder)
    {
        builder.ToTable("MessageReplies");
        builder.Property(r => r.Body).HasMaxLength(4000);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class SiteSettingsConfiguration : IEntityTypeConfiguration<SiteSettings>
{
    public void Configure(EntityTypeBuilder<SiteSettings> builder)
    {
        builder.ToTable("SiteSettings", t => t.HasCheckConstraint("CK_SiteSettings_Single", "[Id] = 1"));
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Localized(s => s.Role, 200);
        builder.Localized(s => s.Headline, 200);
        builder.Localized(s => s.Lead, 500);
        builder.Localized(s => s.Slogan, 40);
        builder.Localized(s => s.Motto, 120);
        builder.Property(s => s.Email).HasMaxLength(254);
        builder.Property(s => s.Phone).HasMaxLength(30);
        builder.Property(s => s.LinkedInUrl).HasMaxLength(500);
        builder.Property(s => s.GitHubUrl).HasMaxLength(500);
    }
}

internal sealed class ActivityLogConfiguration : IEntityTypeConfiguration<ActivityLog>
{
    public void Configure(EntityTypeBuilder<ActivityLog> builder)
    {
        builder.Property(a => a.Text).HasMaxLength(300);
        builder.HasIndex(a => a.At);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class VisitDayConfiguration : IEntityTypeConfiguration<VisitDay>
{
    public void Configure(EntityTypeBuilder<VisitDay> builder) => builder.HasKey(v => v.Day);
}

internal sealed class AssistantSettingsConfiguration : IEntityTypeConfiguration<AssistantSettings>
{
    public void Configure(EntityTypeBuilder<AssistantSettings> builder)
    {
        builder.ToTable("AssistantSettings", t => t.HasCheckConstraint("CK_AssistantSettings_Single", "[Id] = 1"));
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.EnumName(s => s.AnswerLanguage);
        builder.Property(s => s.Prompt).HasMaxLength(4000);
        builder.Property(s => s.Rules).HasMaxLength(4000);
    }
}

internal sealed class AssistantQuestionConfiguration : IEntityTypeConfiguration<AssistantQuestion>
{
    public void Configure(EntityTypeBuilder<AssistantQuestion> builder) => builder.Localized(q => q.Text, 200);
}

internal sealed class AssistantUsageDayConfiguration : IEntityTypeConfiguration<AssistantUsageDay>
{
    public void Configure(EntityTypeBuilder<AssistantUsageDay> builder) => builder.HasKey(u => u.Day);
}

internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder) =>
        builder.Property(u => u.Name).HasMaxLength(100).UseCollation(AppDbContext.TurkishCollation);
}
