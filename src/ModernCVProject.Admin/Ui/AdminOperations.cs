using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModernCVProject.Application.Common;

namespace ModernCVProject.Admin.Ui;

/// <summary>
/// Panel bağlantısı saatlerce açık kalabilir. Her işlem kendi kapsamında çalışır: veritabanı bağlamı
/// paylaşılmaz, işlemi yapan kullanıcı da servislere güncel oturumdan bildirilir.
/// </summary>
public sealed partial class AdminOperations(
    IServiceScopeFactory scopes, AuthenticationStateProvider authentication, ILogger<AdminOperations> logger)
{
    public async Task<TResult> RunAsync<TService, TResult>(Func<TService, Task<TResult>> operation) where TService : notnull
    {
#pragma warning disable BL0013 // Durum saklanmıyor, her işlemde yeniden okunuyor
        var state = await authentication.GetAuthenticationStateAsync();
#pragma warning restore BL0013
        await using var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().Set(state.User);
        return await operation(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public Task RunAsync<TService>(Func<TService, Task> operation) where TService : notnull =>
        RunAsync<TService, bool>(async service =>
        {
            await operation(service);
            return true;
        });

    /// <summary>Kullanıcıya gösterilecek açıklama. Beklenmeyen hatanın ayrıntısı yalnızca günlüğe yazılır.</summary>
    public string Describe(Exception exception)
    {
        if (exception is AppException) return exception.Message;
        LogUnexpected(logger, exception);
        return "Beklenmeyen bir hata oluştu.";
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Panel işlemi başarısız")]
    private static partial void LogUnexpected(ILogger logger, Exception ex);
}
