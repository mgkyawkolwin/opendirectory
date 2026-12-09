using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Infrastructure.Persistence.Repositories;

namespace OpenDirectory.Infrastructure.Persistence;

public static class DependencyInjection
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");
        var databaseName = configuration["MongoDb:Database"]
            ?? throw new InvalidOperationException("MongoDb:Database is not configured.");

        services.AddPersistenceCore(configuration);

        // Factory is used by the page-activity writer (own context); the scoped context is derived from it.
        services.AddDbContextFactory<AppDbContext>(o => o.UseMongoDB(connectionString, databaseName));
        services.AddScoped(sp => sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        return services;
    }

    /// <summary>Registers everything except the database provider (shared with the test composition).</summary>
    public static IServiceCollection AddPersistenceCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ICatalogAdminRepository, CatalogAdminRepository>();
        services.AddScoped<IBusinessRepository, BusinessRepository>();
        services.AddScoped<IEngagementRepository, EngagementRepository>();
        services.AddScoped<IClaimRepository, ClaimRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<ISupportMessageRepository, SupportMessageRepository>();
        services.AddScoped<IBusinessReportRepository, BusinessReportRepository>();
        services.AddScoped<IPageActivityRepository, PageActivityRepository>();
        services.AddScoped<IBannerRepository, BannerRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        return services;
    }
}
