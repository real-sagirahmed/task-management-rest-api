using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using TaskManagement.API.Data;
using TaskManagement.API.DTOs.Auth;
using TaskManagement.API.Services.Implementations;

namespace TaskManagement.Tests.Integration;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestJwtSecret = "IntegrationTest_JwtSigningKey_AtLeast_32Bytes!";
    public const string TestIssuer = "TaskManagementAPI";
    public const string TestAudience = "TaskManagementClient";
    public const string SeedAdminEmail = "admin@taskapi.local";
    public const string SeedAdminPassword = "AdminPassword123!";

    public static readonly JsonSerializerOptions TestJsonOptions = CreateTestJsonOptions();

    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly int _authPermitLimit;

    public CustomWebApplicationFactory(int authPermitLimit = 1000)
    {
        _authPermitLimit = authPermitLimit;
        ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=unused-in-tests;");
        builder.UseSetting("Jwt:Issuer", TestIssuer);
        builder.UseSetting("Jwt:Audience", TestAudience);
        builder.UseSetting("Jwt:AccessTokenExpirationMinutes", "15");
        builder.UseSetting("Jwt:RefreshTokenExpirationDays", "7");
        builder.UseSetting("Jwt:SecretKey", TestJwtSecret);
        builder.UseSetting("RateLimiting:AuthPermitLimit", _authPermitLimit.ToString());
        builder.UseSetting("RateLimiting:WindowSeconds", "60");
        builder.UseSetting("SeedAdmin:FullName", "System Administrator");
        builder.UseSetting("SeedAdmin:Email", SeedAdminEmail);
        builder.UseSetting("SeedAdmin:Password", SeedAdminPassword);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(_connection));
        });
    }

    public HttpClient CreateCookieClient(bool handleCookies = true)
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = handleCookies
        });
    }

    public static async Task<(AuthResponse Auth, string RefreshTokenCookie, string CsrfTokenCookie)> RegisterAndLoginAsync(
        HttpClient client,
        string fullName,
        string email,
        string password = "Password123!")
    {
        var registerRes = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(fullName, email, password, password));
        registerRes.EnsureSuccessStatusCode();

        return await LoginAsync(client, email, password);
    }

    public static async Task<(AuthResponse Auth, string RefreshTokenCookie, string CsrfTokenCookie)> LoginAsync(
        HttpClient client,
        string email,
        string password)
    {
        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        loginRes.EnsureSuccessStatusCode();

        var auth = (await loginRes.Content.ReadFromJsonAsync<AuthResponse>(TestJsonOptions))!;
        var refreshCookie = ExtractCookieValue(loginRes, "refreshToken")!;
        var csrfCookie = ExtractCookieValue(loginRes, "XSRF-TOKEN")!;

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (auth, refreshCookie, csrfCookie);
    }

    public static string? ExtractCookieValue(HttpResponseMessage response, string cookieName)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var setCookieHeaders))
        {
            return null;
        }

        var prefix = $"{cookieName}=";
        foreach (var header in setCookieHeaders)
        {
            if (header.StartsWith(prefix, StringComparison.Ordinal))
            {
                var valuePart = header[prefix.Length..];
                var separatorIndex = valuePart.IndexOf(';');
                return separatorIndex >= 0 ? valuePart[..separatorIndex] : valuePart;
            }
        }

        return null;
    }

    public static string CreateExpiredAccessToken(string userId, string email, string role, string securityStamp)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestJwtSecret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId),
            new(JwtRegisteredClaimNames.Email, email),
            new("role", role),
            new(JwtTokenService.SecurityStampClaimType, securityStamp),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var token = new JwtSecurityToken(
            issuer: TestIssuer,
            audience: TestAudience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-30),
            expires: DateTime.UtcNow.AddMinutes(-5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        await using var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(Services);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private static JsonSerializerOptions CreateTestJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        return options;
    }
}
