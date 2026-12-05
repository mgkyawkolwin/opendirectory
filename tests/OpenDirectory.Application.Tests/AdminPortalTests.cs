using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Services;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Infrastructure.Persistence;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Application.Tests;

public class AdminPortalTests : IDisposable
{
    private readonly TestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<T> Run<T>(User? as_, Func<IServiceProvider, Task<T>> action)
    {
        _host.CurrentUser.Set(as_);
        using var scope = _host.Scope();
        return await action(scope.ServiceProvider);
    }

    private async Task<User> AddUserWithPasswordAsync(string email, UserRole role)
    {
        using var scope = _host.Scope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = new User
        {
            Email = email,
            DisplayName = email.Split('@')[0],
            Role = role,
            PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash("Passw0rd!")
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task Admin_login_accepts_admins_and_rejects_regular_users()
    {
        await AddUserWithPasswordAsync("boss@x.com", UserRole.Admin);
        await AddUserWithPasswordAsync("member@x.com", UserRole.User);

        var ok = await Run(null, sp => sp.GetRequiredService<IAdminAuthService>()
            .LoginAsync(new LoginRequest { Email = "boss@x.com", Password = "Passw0rd!" }, default));
        Assert.Equal("Admin", ok.User.Role);

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => Run(null, sp => sp.GetRequiredService<IAdminAuthService>()
            .LoginAsync(new LoginRequest { Email = "member@x.com", Password = "Passw0rd!" }, default)));
        Assert.Equal(ErrorCodes.AdminRequired, ex.Code);

        // The session issued before the role check must have been revoked again.
        using var scope = _host.Scope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var member = db.Users.Single(u => u.Email == "member@x.com");
        Assert.All(db.RefreshTokens.Where(t => t.UserId == member.Id), t => Assert.NotNull(t.RevokedAt));
    }

    [Fact]
    public async Task Admin_refresh_rotates_tokens_for_admins()
    {
        await AddUserWithPasswordAsync("boss@x.com", UserRole.Admin);
        var login = await Run(null, sp => sp.GetRequiredService<IAdminAuthService>()
            .LoginAsync(new LoginRequest { Email = "boss@x.com", Password = "Passw0rd!" }, default));

        var refreshed = await Run(null, sp => sp.GetRequiredService<IAdminAuthService>()
            .RefreshAsync(new RefreshRequest { RefreshToken = login.RefreshToken }, default));

        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);
    }

    [Fact]
    public async Task Create_user_hashes_password_and_rejects_duplicates()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);

        var created = await Run(admin, sp => sp.GetRequiredService<IAdminService>().CreateUserAsync(new AdminCreateUserRequest
        {
            Username = "NewPerson",
            Email = "New@X.com",
            Password = "Passw0rd!",
            DisplayName = "New Person",
            Role = UserRole.Admin
        }, default));

        Assert.Equal("new@x.com", created.Email);
        Assert.Equal("Admin", created.Role);

        var dup = await Assert.ThrowsAsync<ConflictException>(() => Run(admin, sp => sp.GetRequiredService<IAdminService>()
            .CreateUserAsync(new AdminCreateUserRequest { Username = "another", Email = "new@x.com", Password = "Passw0rd!", DisplayName = "Again" }, default)));
        Assert.Equal(ErrorCodes.EmailTaken, dup.Code);
    }

    [Fact]
    public async Task Disabling_a_user_revokes_refresh_tokens_and_reset_password_changes_hash()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var member = await AddUserWithPasswordAsync("member@x.com", UserRole.User);
        var login = await Run(null, sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest { Email = "member@x.com", Password = "Passw0rd!" }, default));

        var current = await Run(admin, sp => sp.GetRequiredService<IAdminService>().GetUserAsync(member.Id, default));
        var updated = await Run(admin, sp => sp.GetRequiredService<IAdminService>().UpdateUserAsync(member.Id,
            new AdminUpdateUserRequest { IsActive = false, DisplayName = "Renamed", RowVersion = current.RowVersion }, default));

        Assert.False(updated.IsActive);
        Assert.Equal("Renamed", updated.DisplayName);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => Run(null, sp => sp.GetRequiredService<IAuthService>()
            .RefreshAsync(new RefreshRequest { RefreshToken = login.RefreshToken }, default)));

        await Run(admin, async sp =>
        {
            await sp.GetRequiredService<IAdminService>()
                .ResetUserPasswordAsync(member.Id, new AdminResetPasswordRequest { NewPassword = "N3wPassword" }, default);
            return 0;
        });

        using var scope = _host.Scope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var hash = scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.Single(u => u.Id == member.Id).PasswordHash!;
        Assert.True(hasher.Verify("N3wPassword", hash));
    }

    [Fact]
    public async Task Admin_cannot_disable_themselves_and_non_admins_are_forbidden()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var member = await _host.AddUserAsync("member@x.com");

        var self = await Run(admin, sp => sp.GetRequiredService<IAdminService>().GetUserAsync(admin.Id, default));
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => Run(admin, sp => sp.GetRequiredService<IAdminService>()
            .UpdateUserAsync(admin.Id, new AdminUpdateUserRequest { IsActive = false, RowVersion = self.RowVersion }, default)));
        Assert.Equal(ErrorCodes.CannotChangeOwnAccess, ex.Code);

        await Assert.ThrowsAsync<ForbiddenException>(() => Run(member, sp => sp.GetRequiredService<IAdminService>()
            .GetUsersAsync(new AdminUserQuery(), default)));
        await Assert.ThrowsAsync<ForbiddenException>(() => Run(member, sp => sp.GetRequiredService<IDashboardService>()
            .GetAsync(30, default)));
    }

    [Fact]
    public async Task Dashboard_aggregates_users_businesses_and_activity()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var owner = await _host.AddUserAsync("owner@x.com");
        var business = await Run(owner, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(
            new CreateBusinessRequest { Name = "Pho House", CategoryId = _host.CategoryId, CountryCode = "MM", City = "Yangon" }, default));

        var rater = await _host.AddUserAsync("rater@x.com");
        await Run(admin, sp => sp.GetRequiredService<IAdminService>().UpdateBusinessStatusAsync(business.Id,
            new UpdateBusinessStatusRequest { Status = BusinessStatus.Approved, RowVersion = business.RowVersion }, default));
        await Run(rater, sp => sp.GetRequiredService<IEngagementService>().RateAsync(business.Id, new RateBusinessRequest { Rating = 4 }, default));

        await Run(rater, async sp =>
        {
            var activity = sp.GetRequiredService<IPageActivityService>();
            await activity.RecordAsync(new PageActivityEntry(rater.Id, "Home", "GET", "/api/v1/businesses", null, "dev-1", "ios", "en", "10.0.0.1", "test"), default);
            await activity.RecordAsync(new PageActivityEntry(null, "Home", "GET", "/api/v1/businesses", null, "dev-2", "android", "my", "10.0.0.2", "test"), default);
            return 0;
        });

        var dashboard = await Run(admin, sp => sp.GetRequiredService<IDashboardService>().GetAsync(7, default));

        Assert.Equal(7, dashboard.NewUsers.Count);
        Assert.Equal(3, dashboard.Kpis.TotalUsers);
        Assert.Equal(3, dashboard.NewUsers.Sum(d => d.Count));
        Assert.Equal(1, dashboard.Kpis.TotalBusinesses);
        Assert.Equal(1, dashboard.Kpis.TotalRatings);
        Assert.Equal(4d, dashboard.Kpis.AverageRating);
        Assert.Equal(2, dashboard.Kpis.PageViews);
        Assert.Equal(2, dashboard.Kpis.UniqueDevices);
        Assert.Equal(1, dashboard.Kpis.ActiveVisitors);
        Assert.Equal(5, dashboard.RatingDistribution.Count);
        Assert.Equal(1, dashboard.RatingDistribution.Single(r => r.Label == "4").Value);
        Assert.Contains(dashboard.BusinessesByStatus, s => s.Label == "Approved" && s.Value == 1);
        Assert.Contains(dashboard.TopPages, p => p.Label == "Home" && p.Value == 2);
        Assert.Equal(2, dashboard.ActivityByPlatform.Count);
        Assert.Single(dashboard.TopRated);
        Assert.Equal(3, dashboard.RecentUsers.Count);

        var log = await Run(admin, sp => sp.GetRequiredService<IAdminService>()
            .GetActivityAsync(new ActivityQuery { Platform = "ios" }, default));
        Assert.Single(log.Items);
        Assert.Equal("rater@x.com", log.Items[0].UserEmail);
    }
}
