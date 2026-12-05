using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Options;
using OpenDirectory.Infrastructure.Security;

namespace OpenDirectory.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers external-service adapters: clock, password hashing, JWT and social token validation.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SocialAuthOptions>(configuration.GetSection(SocialAuthOptions.SectionName));

        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IObjectStorageUrlSigner, GoogleCloudStorageObjectUrlSigner>();
        services.AddSingleton<IBusinessMediaStorage, GoogleCloudBusinessMediaStorage>();
        services.AddHttpClient<IMapLinkPreviewResolver, OpenGraphMapLinkPreviewResolver>(c => c.Timeout = TimeSpan.FromSeconds(8));

        services.AddHttpClient<GoogleTokenValidator>(c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddHttpClient<FacebookTokenValidator>(c => c.Timeout = TimeSpan.FromSeconds(10));
        services.AddTransient<ISocialTokenValidator>(sp => sp.GetRequiredService<GoogleTokenValidator>());
        services.AddTransient<ISocialTokenValidator>(sp => sp.GetRequiredService<FacebookTokenValidator>());
        return services;
    }
}
