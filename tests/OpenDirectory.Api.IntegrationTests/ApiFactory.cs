using Microsoft.AspNetCore.Hosting;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Infrastructure.Persistence;

namespace OpenDirectory.Api.IntegrationTests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.com";
    public const string AdminPassword = "Admin1234!";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public string CategoryId { get; private set; } = string.Empty;

    static ApiFactory()
    {
        // Program.cs reads configuration eagerly, so provide values through the environment.
        Environment.SetEnvironmentVariable("Jwt__Secret", "integration-test-secret-integration-test-secret");
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", "mongodb://127.0.0.1:27017");
        Environment.SetEnvironmentVariable("MongoDb__Database", "integration_test_db");
        Environment.SetEnvironmentVariable("RateLimiting__AuthPermitLimit", "100000");
        Environment.SetEnvironmentVariable("Serilog__MinimumLevel__Default", "Warning");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextFactory<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<IUnitOfWork>();

            services.AddDbContextFactory<AppDbContext>(o => o.UseSqlite(_connection));
            services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        });
    }

    public void Initialize()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();

        var category = new Category { NameEn = "Restaurants", NameMy = "စားသောက်ဆိုင်" };
        db.Categories.Add(category);
        db.Countries.Add(new Country { Code = "MM", NameEn = "Myanmar", NameMy = "မြန်မာ" });
        db.Users.Add(new User
        {
            Email = AdminEmail,
            DisplayName = "Admin",
            Role = UserRole.Admin,
            PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(AdminPassword)
        });
        db.SaveChanges();
        CategoryId = category.Id;
    }

    public T WithDb<T>(Func<AppDbContext, T> query)
    {
        using var scope = Services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _connection.Dispose();
    }
}

public static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static Task<T?> ReadAsync<T>(this HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<T>(Options);

    public static void Bearer(this HttpClient client, string? token) =>
        client.DefaultRequestHeaders.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);
}
