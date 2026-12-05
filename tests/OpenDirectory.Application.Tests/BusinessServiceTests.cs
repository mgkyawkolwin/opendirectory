using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Services;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Application.Tests;

public class BusinessServiceTests : IDisposable
{
    private readonly TestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<T> Run<T>(User? as_, Func<IServiceProvider, Task<T>> action)
    {
        _host.CurrentUser.Set(as_);
        using var scope = _host.Scope();
        return await action(scope.ServiceProvider);
    }

    private CreateBusinessRequest NewBusiness(string name = "Pho House") => new()
    {
        Name = name,
        CategoryId = _host.CategoryId,
        CountryCode = "mm",
        City = "Yangon"
    };

    private Task<BusinessDetailDto> Create(User owner, string name = "Pho House") =>
        Run(owner, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(NewBusiness(name), default));

    private Task<BusinessDetailDto> Approve(User admin, string id, int rowVersion) =>
        Run(admin, sp => sp.GetRequiredService<IAdminService>()
            .UpdateBusinessStatusAsync(id, new UpdateBusinessStatusRequest { Status = BusinessStatus.Approved, RowVersion = rowVersion }, default));

    [Fact]
    public async Task User_created_business_starts_pending_and_is_hidden_from_public()
    {
        var owner = await _host.AddUserAsync("owner@x.com");
        var created = await Create(owner);

        Assert.Equal("Pending", created.Status);
        Assert.Equal("MM", created.CountryCode);

        var publicList = await Run(null, sp => sp.GetRequiredService<IBusinessService>().SearchAsync(new BusinessListRequest(), default));
        Assert.Equal(0, publicList.TotalCount);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            Run(null, sp => sp.GetRequiredService<IBusinessService>().GetAsync(created.Id, default)));

        // Owner can still see it, in "mine" and by id.
        var mine = await Run(owner, sp => sp.GetRequiredService<IBusinessService>().GetMineAsync(new BusinessListRequest(), default));
        Assert.Single(mine.Items);
        Assert.NotNull(await Run(owner, sp => sp.GetRequiredService<IBusinessService>().GetAsync(created.Id, default)));
    }

    [Fact]
    public async Task Social_links_are_saved_trimmed_and_blank_links_become_null()
    {
        var owner = await _host.AddUserAsync("owner@x.com");
        var created = await Run(owner, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(
            new CreateBusinessRequest
            {
                Name = "Pho House", CategoryId = _host.CategoryId, CountryCode = "MM",
                FacebookUrl = " https://facebook.com/pho ",
                InstagramUrl = "https://instagram.com/pho",
                TiktokUrl = "   ",
                YoutubeUrl = "https://youtube.com/@pho"
            }, default));

        Assert.Equal("https://facebook.com/pho", created.FacebookUrl);
        Assert.Equal("https://instagram.com/pho", created.InstagramUrl);
        Assert.Null(created.TiktokUrl);
        Assert.Equal("https://youtube.com/@pho", created.YoutubeUrl);
    }

    [Theory]
    [InlineData("facebook")]
    [InlineData("instagram")]
    [InlineData("tiktok")]
    [InlineData("youtube")]
    public async Task Social_links_must_be_http_urls(string network)
    {
        var owner = await _host.AddUserAsync("owner@x.com");
        const string bad = "javascript:alert(1)";
        var request = new CreateBusinessRequest
        {
            Name = "Pho House", CategoryId = _host.CategoryId, CountryCode = "MM",
            FacebookUrl = network == "facebook" ? bad : null,
            InstagramUrl = network == "instagram" ? bad : null,
            TiktokUrl = network == "tiktok" ? bad : null,
            YoutubeUrl = network == "youtube" ? bad : null
        };

        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() =>
            Run(owner, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(request, default)));
    }

    [Fact]
    public async Task Admin_approval_makes_business_public()
    {
        var owner = await _host.AddUserAsync("owner@x.com");
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var created = await Create(owner);

        var approved = await Approve(admin, created.Id, created.RowVersion);
        Assert.Equal("Approved", approved.Status);
        Assert.Equal(created.RowVersion + 1, approved.RowVersion);

        var publicList = await Run(null, sp => sp.GetRequiredService<IBusinessService>().SearchAsync(new BusinessListRequest(), default));
        Assert.Single(publicList.Items);
    }

    [Fact]
    public async Task Update_with_stale_row_version_is_rejected()
    {
        var owner = await _host.AddUserAsync("owner@x.com");
        var created = await Create(owner);

        var update = new UpdateBusinessRequest
        {
            Name = "Renamed", CategoryId = _host.CategoryId, CountryCode = "MM", RowVersion = created.RowVersion
        };
        var updated = await Run(owner, sp => sp.GetRequiredService<IBusinessService>().UpdateAsync(created.Id, update, default));
        Assert.Equal("Renamed", updated.Name);
        Assert.Equal(created.RowVersion + 1, updated.RowVersion);

        // Second writer still holds the original version.
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() =>
            Run(owner, sp => sp.GetRequiredService<IBusinessService>().UpdateAsync(created.Id, update with { Name = "Other" }, default)));
    }

    [Fact]
    public async Task Concurrent_database_update_triggers_conflict_at_save_time()
    {
        var owner = await _host.AddUserAsync("owner@x.com");
        var created = await Create(owner);

        _host.CurrentUser.Set(owner);
        using var scope = _host.Scope();
        var repo = scope.ServiceProvider.GetRequiredService<Application.Abstractions.IBusinessRepository>();
        var uow = scope.ServiceProvider.GetRequiredService<Application.Abstractions.IUnitOfWork>();
        var loaded = await repo.GetByIdAsync(created.Id, default);

        // Someone else changes the row after we loaded it.
        using (var other = _host.Scope())
        {
            var otherRepo = other.ServiceProvider.GetRequiredService<Application.Abstractions.IBusinessRepository>();
            var row = await otherRepo.GetByIdAsync(created.Id, default);
            row!.Name = "Changed elsewhere";
            await other.ServiceProvider.GetRequiredService<Application.Abstractions.IUnitOfWork>().SaveChangesAsync();
        }

        loaded!.Name = "My change";
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => uow.SaveChangesAsync());
    }

    [Fact]
    public async Task Non_owner_cannot_update_or_delete()
    {
        var owner = await _host.AddUserAsync("owner@x.com");
        var other = await _host.AddUserAsync("other@x.com");
        var created = await Create(owner);

        var update = new UpdateBusinessRequest { Name = "Hack", CategoryId = _host.CategoryId, CountryCode = "MM", RowVersion = created.RowVersion };
        var ex = await Assert.ThrowsAsync<ForbiddenException>(() =>
            Run(other, sp => sp.GetRequiredService<IBusinessService>().UpdateAsync(created.Id, update, default)));
        Assert.Equal(ErrorCodes.NotOwner, ex.Code);

        _host.CurrentUser.Set(other);
        using var scope = _host.Scope();
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            scope.ServiceProvider.GetRequiredService<IBusinessService>().DeleteAsync(created.Id, default));
    }

    [Fact]
    public async Task Create_validates_category_and_country()
    {
        var owner = await _host.AddUserAsync("owner@x.com");

        await Assert.ThrowsAsync<NotFoundException>(() => Run(owner, sp => sp.GetRequiredService<IBusinessService>()
            .CreateAsync(NewBusiness() with { CategoryId = "ffffffffffffffffffffffff" }, default)));
        await Assert.ThrowsAsync<NotFoundException>(() => Run(owner, sp => sp.GetRequiredService<IBusinessService>()
            .CreateAsync(NewBusiness() with { CountryCode = "ZZ" }, default)));
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() => Run(owner, sp => sp.GetRequiredService<IBusinessService>()
            .CreateAsync(NewBusiness() with { Name = "" }, default)));
    }

    [Fact]
    public async Task Create_requires_authentication()
    {
        await Assert.ThrowsAsync<UnauthorizedAppException>(() =>
            Run(null, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(NewBusiness(), default)));
    }

    [Fact]
    public async Task Search_filters_sorts_and_pages()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        for (var i = 1; i <= 5; i++)
            await Create(admin, $"Shop {i}"); // admin-created listings are auto-approved

        var page1 = await Run(null, sp => sp.GetRequiredService<IBusinessService>()
            .SearchAsync(new BusinessListRequest { Page = 1, PageSize = 2, Sort = BusinessSort.Name }, default));
        Assert.Equal(5, page1.TotalCount);
        Assert.True(page1.HasMore);
        Assert.Equal(["Shop 1", "Shop 2"], page1.Items.Select(i => i.Name));

        var last = await Run(null, sp => sp.GetRequiredService<IBusinessService>()
            .SearchAsync(new BusinessListRequest { Page = 3, PageSize = 2, Sort = BusinessSort.Name }, default));
        Assert.Single(last.Items);
        Assert.False(last.HasMore);

        var filtered = await Run(null, sp => sp.GetRequiredService<IBusinessService>()
            .SearchAsync(new BusinessListRequest { Search = "Shop 3" }, default));
        Assert.Single(filtered.Items);

        var wildcard = await Run(null, sp => sp.GetRequiredService<IBusinessService>()
            .SearchAsync(new BusinessListRequest { Search = "%" }, default));
        Assert.Empty(wildcard.Items);
    }
}
