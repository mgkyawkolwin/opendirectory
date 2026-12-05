using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Services;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Application.Tests;

public class EngagementServiceTests : IDisposable
{
    private readonly TestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<T> Run<T>(User? as_, Func<IServiceProvider, Task<T>> action)
    {
        _host.CurrentUser.Set(as_);
        using var scope = _host.Scope();
        return await action(scope.ServiceProvider);
    }

    private async Task<string> ApprovedBusinessAsync()
    {
        var admin = await _host.AddUserAsync($"admin{Guid.NewGuid():N}@x.com", UserRole.Admin);
        var created = await Run(admin, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(
            new CreateBusinessRequest { Name = "Shop", CategoryId = _host.CategoryId, CountryCode = "MM" }, default));
        return created.Id;
    }

    [Fact]
    public async Task Like_is_idempotent_and_unlike_decrements()
    {
        var id = await ApprovedBusinessAsync();
        var user = await _host.AddUserAsync("u@x.com");

        var first = await Run(user, sp => sp.GetRequiredService<IEngagementService>().LikeAsync(id, default));
        var again = await Run(user, sp => sp.GetRequiredService<IEngagementService>().LikeAsync(id, default));
        Assert.Equal(1, first.LikeCount);
        Assert.Equal(1, again.LikeCount);
        Assert.True(again.IsLiked);

        var removed = await Run(user, sp => sp.GetRequiredService<IEngagementService>().UnlikeAsync(id, default));
        Assert.Equal(0, removed.LikeCount);
        Assert.False(removed.IsLiked);
    }

    [Fact]
    public async Task Favorites_appear_in_favorites_listing()
    {
        var id = await ApprovedBusinessAsync();
        var user = await _host.AddUserAsync("u@x.com");

        var state = await Run(user, sp => sp.GetRequiredService<IEngagementService>().FavoriteAsync(id, default));
        Assert.Equal(1, state.FavoriteCount);

        var list = await Run(user, sp => sp.GetRequiredService<IBusinessService>().GetFavoritesAsync(new BusinessListRequest(), default));
        var item = Assert.Single(list.Items);
        Assert.True(item.IsFavorite);

        await Run(user, sp => sp.GetRequiredService<IEngagementService>().UnfavoriteAsync(id, default));
        var empty = await Run(user, sp => sp.GetRequiredService<IBusinessService>().GetFavoritesAsync(new BusinessListRequest(), default));
        Assert.Empty(empty.Items);
    }

    [Fact]
    public async Task Ratings_are_upserted_and_average_recalculated()
    {
        var id = await ApprovedBusinessAsync();
        var u1 = await _host.AddUserAsync("u1@x.com");
        var u2 = await _host.AddUserAsync("u2@x.com");

        await Run(u1, sp => sp.GetRequiredService<IEngagementService>().RateAsync(id, new RateBusinessRequest { Rating = 5, Comment = " Great " }, default));
        var state = await Run(u2, sp => sp.GetRequiredService<IEngagementService>().RateAsync(id, new RateBusinessRequest { Rating = 2 }, default));
        Assert.Equal(2, state.RatingCount);
        Assert.Equal(3.5, state.RatingAvg);

        // Re-rating replaces the previous value rather than adding another row.
        var updated = await Run(u2, sp => sp.GetRequiredService<IEngagementService>().RateAsync(id, new RateBusinessRequest { Rating = 4, Comment = "Better" }, default));
        Assert.Equal(2, updated.RatingCount);
        Assert.Equal(4.5, updated.RatingAvg);
        Assert.Equal(4, updated.MyRating);

        var ratings = await Run(null, sp => sp.GetRequiredService<IEngagementService>().GetRatingsAsync(id, 1, 10, default));
        Assert.Equal(2, ratings.TotalCount);

        var removed = await Run(u1, sp => sp.GetRequiredService<IEngagementService>().RemoveRatingAsync(id, default));
        Assert.Equal(1, removed.RatingCount);
        Assert.Equal(4, removed.RatingAvg);
    }

    [Fact]
    public async Task Invalid_rating_value_is_rejected()
    {
        var id = await ApprovedBusinessAsync();
        var user = await _host.AddUserAsync("u@x.com");
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() =>
            Run(user, sp => sp.GetRequiredService<IEngagementService>().RateAsync(id, new RateBusinessRequest { Rating = 6 }, default)));
    }

    [Fact]
    public async Task Owner_cannot_rate_own_business()
    {
        var owner = await _host.AddUserAsync("o@x.com", UserRole.Admin);
        var created = await Run(owner, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(
            new CreateBusinessRequest { Name = "Mine", CategoryId = _host.CategoryId, CountryCode = "MM" }, default));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Run(owner, sp => sp.GetRequiredService<IEngagementService>().RateAsync(created.Id, new RateBusinessRequest { Rating = 5 }, default)));
        Assert.Equal(ErrorCodes.CannotRateOwnBusiness, ex.Code);
    }

    [Fact]
    public async Task Pending_business_cannot_be_liked()
    {
        var owner = await _host.AddUserAsync("o@x.com");
        var user = await _host.AddUserAsync("u@x.com");
        var created = await Run(owner, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(
            new CreateBusinessRequest { Name = "Pending", CategoryId = _host.CategoryId, CountryCode = "MM" }, default));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            Run(user, sp => sp.GetRequiredService<IEngagementService>().LikeAsync(created.Id, default)));
        Assert.Equal(ErrorCodes.BusinessNotApproved, ex.Code);
    }

    [Fact]
    public async Task Engagement_requires_authentication()
    {
        var id = await ApprovedBusinessAsync();
        await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            Run(null, sp => sp.GetRequiredService<IEngagementService>().LikeAsync(id, default)));
    }
}

public class AdminAndProfileTests : IDisposable
{
    private readonly TestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<T> Run<T>(User? as_, Func<IServiceProvider, Task<T>> action)
    {
        _host.CurrentUser.Set(as_);
        using var scope = _host.Scope();
        return await action(scope.ServiceProvider);
    }

    [Fact]
    public async Task Non_admin_cannot_use_admin_service()
    {
        var user = await _host.AddUserAsync("u@x.com");
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            Run(user, sp => sp.GetRequiredService<IAdminService>().GetUsersAsync(new AdminUserQuery(), default)));
        Assert.Equal(ErrorCodes.AdminRequired, ex.Code);
    }

    [Fact]
    public async Task Admin_can_disable_user_but_not_self()
    {
        var admin = await _host.AddUserAsync("a@x.com", UserRole.Admin);
        var user = await _host.AddUserAsync("u@x.com");

        var disabled = await Run(admin, sp => sp.GetRequiredService<IAdminService>()
            .UpdateUserAsync(user.Id, new AdminUpdateUserRequest { IsActive = false, RowVersion = user.RowVersion }, default));
        Assert.False(disabled.IsActive);

        await Assert.ThrowsAsync<BusinessRuleException>(() => Run(admin, sp => sp.GetRequiredService<IAdminService>()
            .UpdateUserAsync(admin.Id, new AdminUpdateUserRequest { IsActive = false, RowVersion = admin.RowVersion }, default)));

        var list = await Run(admin, sp => sp.GetRequiredService<IAdminService>()
            .GetUsersAsync(new AdminUserQuery { IsActive = false }, default));
        Assert.Single(list.Items);
    }

    [Fact]
    public async Task Profile_update_uses_row_version()
    {
        var user = await _host.AddUserAsync("u@x.com");
        var request = new UpdateProfileRequest { DisplayName = "New Name", PreferredLanguage = "my", RowVersion = user.RowVersion };

        var updated = await Run(user, sp => sp.GetRequiredService<IUserService>().UpdateCurrentAsync(request, default));
        Assert.Equal("New Name", updated.DisplayName);
        Assert.Equal("my", updated.PreferredLanguage);

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
            Run(user, sp => sp.GetRequiredService<IUserService>().UpdateCurrentAsync(request, default)));
    }

    [Fact]
    public async Task Page_activity_is_persisted_and_never_throws()
    {
        using var scope = _host.Scope();
        var service = scope.ServiceProvider.GetRequiredService<IPageActivityService>();
        await service.RecordAsync(new Application.Abstractions.PageActivityEntry(
            null, "Home", "GET", "/api/v1/businesses", "?page=1", "dev", "android", "my", "127.0.0.1", "ua"), default);

        using var verify = _host.Scope();
        var db = verify.ServiceProvider.GetRequiredService<Infrastructure.Persistence.AppDbContext>();
        var log = Assert.Single(db.PageActivityLogs.ToList());
        Assert.Equal("Home", log.PageName);
        Assert.Equal("android", log.Platform);
    }
}
