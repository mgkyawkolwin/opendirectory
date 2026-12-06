using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OpenDirectory.Application;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Infrastructure;
using OpenDirectory.Infrastructure.Persistence;

namespace OpenDirectory.Application.Tests;

public sealed class FakeCurrentUser : ICurrentUser
{
    public string? UserId { get; set; }
    public bool IsAdmin { get; set; }
    public string? Language { get; set; }
    public bool IsAuthenticated => !string.IsNullOrEmpty(UserId);

    public void Set(User? user)
    {
        UserId = user?.Id;
        IsAdmin = user?.Role == UserRole.Admin;
    }
}

public sealed class FakeSocialValidator : ISocialTokenValidator
{
    public ExternalProvider Provider => ExternalProvider.Google;
    public SocialProfile? Profile { get; set; }

    public Task<SocialProfile?> ValidateAsync(string token, CancellationToken ct) =>
        Task.FromResult(token == "valid" ? Profile : null);
}

/// <summary>Composes the real Application + Infrastructure services on an in-memory SQLite database.</summary>
public sealed class TestHost : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly ServiceProvider _provider;

    public FakeCurrentUser CurrentUser { get; } = new();
    public FakeSocialValidator Social { get; } = new();
    public string CategoryId { get; private set; } = string.Empty;

    public TestHost()
    {
        _connection.Open();

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Secret"] = "unit-test-secret-unit-test-secret-1234567890",
            ["Jwt:Issuer"] = "test",
            ["Jwt:Audience"] = "test"
        }).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(config);
        services.AddApplication();
        services.AddInfrastructure(config);
        services.AddPersistenceCore(config);
        services.AddDbContextFactory<AppDbContext>(o => o.UseSqlite(_connection));
        services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddSingleton<ICurrentUser>(CurrentUser);
        services.RemoveAll<ISocialTokenValidator>();
        services.AddSingleton<ISocialTokenValidator>(Social);
        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();

        var category = new Category { NameEn = "Restaurants", NameMy = "စားသောက်ဆိုင်" };
        db.Categories.Add(category);
        db.Countries.Add(new Country { Code = "MM", NameEn = "Myanmar", NameMy = "မြန်မာ" });
        db.SaveChanges();
        CategoryId = category.Id;
    }

    /// <summary>Creates a new DI scope (equivalent to one HTTP request).</summary>
    public IServiceScope Scope() => _provider.CreateScope();

    public async Task<User> AddUserAsync(string email, UserRole role = UserRole.User, bool active = true)
    {
        using var scope = Scope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = new User { Email = email, DisplayName = email.Split('@')[0], Role = role, IsActive = active };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public void Dispose()
    {
        _provider.Dispose();
        _connection.Dispose();
    }
}
