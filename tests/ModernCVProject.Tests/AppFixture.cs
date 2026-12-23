using System.Data.Common;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using ModernCVProject.Application.Users;
using ModernCVProject.Domain;
using ModernCVProject.Infrastructure.Data;
using ModernCVProject.Infrastructure.Identity;

[assembly: AssemblyFixture(typeof(ModernCVProject.Tests.AppFixture))]

namespace ModernCVProject.Tests;

/// <summary>
/// Uygulamayı gerçek bir SQL Server'da, yalnızca testlere ait geçici bir veritabanıyla çalıştırır.
/// Varsayılan sunucu LocalDB'dir. Başka bir sunucu için MODERNCV_TEST_SQL ortam değişkenini tanımlayın.
/// </summary>
public sealed partial class AppFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string SetupKey = "yalnizca-testler-icin-anahtar";
    public const string PanelPath = "/gizli-panel-testi";
    public const string AdminEmail = "admin@example.com";
    public const string Password = "test-sifresi-123";

    private readonly string _database = $"ModernCVProject_Test_{Guid.NewGuid():N}";
    public string SqlServer { get; } = Environment.GetEnvironmentVariable("MODERNCV_TEST_SQL")
        ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

    public HttpClient Admin { get; private set; } = null!;
    public HttpClient Editor { get; private set; } = null!;
    public HttpClient Viewer { get; private set; } = null!;
    public HttpClient Visitor { get; private set; } = null!;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", new SqlConnectionStringBuilder(SqlServer) { InitialCatalog = _database }.ConnectionString);
        builder.UseSetting("Setup:Key", SetupKey);
        builder.UseSetting("Admin:Path", PanelPath);
        builder.ConfigureServices(services =>
        {
            services.ConfigureDbContext<AppDbContext>(options => options.AddInterceptors(new SqlServer2014Guard()));
            services.AddSingleton<IStartupFilter, ClientAddressFilter>();
        });
    }

    public async ValueTask InitializeAsync()
    {
        // Hosting'deki SQL Server 2014 ile aynı uyumluluk düzeyi
        await ExecuteOnServerAsync($"CREATE DATABASE [{_database}]; ALTER DATABASE [{_database}] SET COMPATIBILITY_LEVEL = 120");
        Visitor = NewClient();
        await using (var scope = Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<ISetupService>().CompleteAsync(new SetupRequest
            {
                Key = SetupKey, Name = "Test Yönetici", Email = AdminEmail, Password = Password, PasswordAgain = Password,
            }, TestContext.Current.CancellationToken);
        Admin = await LoginAsync(AdminEmail);
        Editor = await CreateAndLoginAsync("editor@example.com", UserRole.Editor);
        Viewer = await CreateAndLoginAsync("viewer@example.com", UserRole.Viewer);
    }

    /// <summary>Her istemci ayrı bir IP adresinden gelir, böylece testler birbirinin deneme hakkını tüketmez.</summary>
    public HttpClient NewClient(WebApplicationFactory<Program>? host = null)
    {
        var client = (host ?? this).CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(ClientAddressFilter.Header, new IPAddress(Random.Shared.NextInt64(1, uint.MaxValue)).ToString());
        return client;
    }

    public async Task<HttpClient> LoginAsync(string email, string password = Password)
    {
        var key = await EnrolAsync(email);
        var client = NewClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password, code = Totp.Now(key) });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return client;
    }

    /// <summary>Kullanıcının telefonunu tanıtır ve anahtarını döndürür.</summary>
    public async Task<string> EnrolAsync(string email)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = (await users.FindByEmailAsync(email))!;
        await users.ResetAuthenticatorKeyAsync(user);
        await users.SetTwoFactorEnabledAsync(user, true);
        return (await users.GetAuthenticatorKeyAsync(user))!;
    }

    private async Task<HttpClient> CreateAndLoginAsync(string email, UserRole role)
    {
        var response = await Admin.PostAsJsonAsync("/api/users", new { name = role.ToString(), email, role = role.ToString(), password = Password });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await LoginAsync(email);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        SqlConnection.ClearAllPools();
        await ExecuteOnServerAsync($"IF DB_ID('{_database}') IS NOT NULL BEGIN ALTER DATABASE [{_database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_database}] END");
    }

    private async Task ExecuteOnServerAsync(string sql)
    {
        await using var connection = new SqlConnection(new SqlConnectionStringBuilder(SqlServer) { InitialCatalog = "master" }.ConnectionString);
        await connection.OpenAsync();
        foreach (var statement in sql.StartsWith("IF", StringComparison.Ordinal) ? [sql] : sql.Split(';'))
        {
            await using var command = new SqlCommand(statement, connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    private sealed class ClientAddressFilter : IStartupFilter
    {
        public const string Header = "X-Test-Address";

        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                if (IPAddress.TryParse(context.Request.Headers[Header], out var address)) context.Connection.RemoteIpAddress = address;
                return following(context);
            });
            next(app);
        };
    }

    /// <summary>
    /// Test sunucusu daha yeni olduğu için 2014'te bulunmayan işlevleri kabul edebilir.
    /// Bu denetim, böyle bir komut üretildiğinde testi düşürür.
    /// </summary>
    private sealed partial class SqlServer2014Guard : DbCommandInterceptor
    {
        [GeneratedRegex(@"\b(OPENJSON|JSON_VALUE|JSON_QUERY|JSON_MODIFY|STRING_AGG|STRING_SPLIT|CONCAT_WS|TRANSLATE|TRIM|GREATEST|LEAST|DATETRUNC|GENERATE_SERIES|DATE_BUCKET|AT\s+TIME\s+ZONE|IS\s+(NOT\s+)?DISTINCT\s+FROM|DROP\s+\w+\s+IF\s+EXISTS)\b", RegexOptions.IgnoreCase)]
        private static partial Regex NewerSyntax();

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Check(command);
            return new(result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Check(command);
            return new(result);
        }

        private static void Check(DbCommand command)
        {
            if (NewerSyntax().Match(command.CommandText) is { Success: true } match)
                throw new InvalidOperationException($"SQL Server 2014'te olmayan söz dizimi: {match.Value}\n{command.CommandText}");
        }
    }
}
