using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Services;

namespace OpenDirectory.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<IAuthService>(includeInternalTypes: true);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IClaimService, ClaimService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ISupportService, SupportService>();
        services.AddScoped<ISupportAdminService, SupportAdminService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<ICatalogAdminService, CatalogAdminService>();
        services.AddScoped<IBusinessService, BusinessService>();
        services.AddScoped<IEngagementService, EngagementService>();
        services.AddScoped<IBusinessReportService, BusinessReportService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IAdminAuthService, AdminAuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IPageActivityService, PageActivityService>();
        services.AddScoped<IBannerService, BannerService>();
        return services;
    }
}
