using Microsoft.Extensions.DependencyInjection;
using ModernCVProject.Application.Assistant;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Content;
using ModernCVProject.Application.Dashboard;
using ModernCVProject.Application.Messages;
using ModernCVProject.Application.Site;

namespace ModernCVProject.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddSingleton(TimeProvider.System)
        .AddScoped<CurrentUser>()
        .AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>())
        .AddScoped<ICrudService<ProjectDto>, ProjectService>()
        .AddScoped<ICrudService<ExperienceDto>, ExperienceService>()
        .AddScoped<ICrudService<SkillGroupDto>, SkillGroupService>()
        .AddScoped<ICrudService<EducationDto>, EducationService>()
        .AddScoped<IMessageService, MessageService>()
        .AddSingleton<SiteContentCache>()
        .AddScoped<ISiteService, SiteService>()
        .AddScoped<IDashboardService, DashboardService>()
        .AddScoped<ICvKnowledge, CvKnowledge>()
        .AddScoped<IAssistantService, AssistantService>()
        .AddScoped<IAssistantAdminService, AssistantAdminService>();
}
