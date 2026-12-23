using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using ModernCVProject.Admin;
using ModernCVProject.Application.Assistant;
using ModernCVProject.Application.Common;
using ModernCVProject.Application.Content;
using ModernCVProject.Application.Dashboard;
using ModernCVProject.Application.Messages;
using ModernCVProject.Application.Site;
using ModernCVProject.Application.Users;
using ModernCVProject.Web.Infrastructure;

namespace ModernCVProject.Web.Api;

internal static class ApiEndpoints
{
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        // Herkese açık
        api.MapGet("/site", (ISiteService site, CancellationToken ct) => site.GetContentAsync(ct));
        api.MapPost("/contact", async (ContactRequest request, IMessageService messages, CancellationToken ct) =>
        {
            await messages.SubmitAsync(request, ct);
            return Results.Accepted();
        }).RequireRateLimiting(RateLimits.Contact);

        api.MapPost("/assistant/ask", (AskRequest request, IAssistantService assistant, CancellationToken ct) => assistant.AskAsync(request, ct))
            .RequireRateLimiting(RateLimits.Assistant).WithMetadata(new RequestSizeLimitAttribute(100_000));

        MapAuth(api.MapGroup("/auth"));

        // Giriş gerektiren uçlar. Rol kuralları servislerde uygulanır, böylece panel ve API aynı kurala uyar.
        var secure = api.MapGroup("").RequireAuthorization();
        MapCrud<ICrudService<ProjectDto>, ProjectDto>(secure.MapGroup("/projects"));
        MapCrud<ICrudService<ExperienceDto>, ExperienceDto>(secure.MapGroup("/experiences"));
        MapCrud<ICrudService<SkillGroupDto>, SkillGroupDto>(secure.MapGroup("/skill-groups"));
        MapCrud<ICrudService<EducationDto>, EducationDto>(secure.MapGroup("/educations"));
        MapCrud<IUserService, UserDto>(secure.MapGroup("/users").RequireAuthorization(AdminPolicies.AdminOnly), restorable: false);
        MapMessages(secure.MapGroup("/messages"));

        secure.MapGet("/settings", (ISiteService site, CancellationToken ct) => site.GetSettingsAsync(ct)).RequireAuthorization(AdminPolicies.AdminOnly);
        secure.MapPut("/settings", async (SettingsDto dto, ISiteService site, CancellationToken ct) =>
        {
            await site.UpdateSettingsAsync(dto, ct);
            return Results.NoContent();
        }).RequireAuthorization(AdminPolicies.AdminOnly);
        var assistant = secure.MapGroup("/assistant").RequireAuthorization(AdminPolicies.AdminOnly);
        assistant.MapGet("/settings", (IAssistantAdminService service, CancellationToken ct) => service.GetSettingsAsync(ct));
        assistant.MapPut("/settings", async (AssistantSettingsDto dto, IAssistantAdminService service, CancellationToken ct) =>
        {
            await service.UpdateSettingsAsync(dto, ct);
            return Results.NoContent();
        });
        assistant.MapGet("/usage", (IAssistantAdminService service, CancellationToken ct) => service.GetUsageAsync(ct));
        secure.MapGet("/dashboard", (IDashboardService dashboard, CancellationToken ct) => dashboard.GetAsync(ct));
        secure.MapGet("/search", (string q, IDashboardService dashboard, CancellationToken ct) => dashboard.SearchAsync(q, ct));
    }

    private sealed record LoginRequest(string? Email, string? Password, string? Code);

    private sealed record ReadRequest(bool Read);

    private static void MapAuth(RouteGroupBuilder group)
    {
        group.MapPost("/login", async (LoginRequest request, ILoginService login) =>
        {
            await login.LoginAsync(request.Email ?? "", request.Password ?? "", request.Code);
            return Results.NoContent();
        }).RequireRateLimiting(AdminPolicies.LoginRateLimit);
        group.MapPost("/logout", async (ILoginService login) =>
        {
            await login.LogoutAsync();
            return Results.NoContent();
        }).RequireAuthorization();
        group.MapGet("/me", (ClaimsPrincipal user) => new
        {
            Name = user.FindFirstValue(ClaimTypes.GivenName),
            Email = user.FindFirstValue(ClaimTypes.Email),
            Role = user.FindFirstValue(ClaimTypes.Role),
        }).RequireAuthorization();
    }

    private static void MapList<TService, TDto>(RouteGroupBuilder group) where TService : IListService<TDto> where TDto : class, IDto
    {
        group.MapGet("/", ([AsParameters] ListParameters query, TService service, CancellationToken ct) => service.ListAsync(query.ToQuery(), ct));
        group.MapGet("/{id:int}", (int id, TService service, CancellationToken ct) => service.GetAsync(id, ct));
        group.MapDelete("/{id:int}", async (int id, TService service, CancellationToken ct) =>
        {
            await service.DeleteAsync(id, ct);
            return Results.NoContent();
        });
    }

    private static void MapRestore<TService>(RouteGroupBuilder group) where TService : notnull =>
        group.MapPost("/{id:int}/restore", async (int id, TService service, CancellationToken ct) =>
        {
            await ((IRestorable)(object)service).RestoreAsync(id, ct);
            return Results.NoContent();
        });

    private static void MapCrud<TService, TDto>(RouteGroupBuilder group, bool restorable = true)
        where TService : ICrudService<TDto> where TDto : class, IDto
    {
        MapList<TService, TDto>(group);
        if (restorable) MapRestore<TService>(group);
        group.MapPost("/", async (TDto dto, TService service, HttpContext context, CancellationToken ct) =>
        {
            var created = await service.CreateAsync(dto, ct);
            return Results.Created($"{context.Request.Path.Value!.TrimEnd('/')}/{created.Id}", created);
        });
        group.MapPut("/{id:int}", (int id, TDto dto, TService service, CancellationToken ct) => service.UpdateAsync(id, dto, ct));
    }

    private static void MapMessages(RouteGroupBuilder group)
    {
        MapList<IMessageService, MessageDto>(group);
        MapRestore<IMessageService>(group);
        group.MapGet("/unread", (IMessageService messages, CancellationToken ct) => messages.UnreadAsync(ct));
        group.MapPost("/read-all", async (IMessageService messages, CancellationToken ct) =>
        {
            await messages.MarkAllReadAsync(ct);
            return Results.NoContent();
        });
        group.MapPut("/{id:int}/read", async (int id, ReadRequest request, IMessageService messages, CancellationToken ct) =>
        {
            await messages.SetReadAsync(id, request.Read, ct);
            return Results.NoContent();
        });
        group.MapPost("/{id:int}/replies", async (int id, ReplyRequest request, IMessageService messages, CancellationToken ct) =>
            Results.Ok(new { Emailed = await messages.ReplyAsync(id, request, ct) }));
    }

    /// <summary>Liste adresindeki isteğe bağlı parametreler: ?search=&amp;status=&amp;group=&amp;sort=&amp;desc=&amp;page=&amp;pageSize=</summary>
    private sealed record ListParameters(string? Search, string? Status, string? Group, string? Sort, bool? Desc, int? Page, int? PageSize)
    {
        public ListQuery ToQuery()
        {
            var defaults = new ListQuery();
            return new ListQuery(Search, Status, Group, Sort, Desc ?? false, Page ?? defaults.Page, PageSize ?? defaults.PageSize);
        }
    }
}
