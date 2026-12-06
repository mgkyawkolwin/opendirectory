using Microsoft.Extensions.DependencyInjection;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Services;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Application.Tests;

public class CatalogAdminServiceTests : IDisposable
{
    private readonly TestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<T> Run<T>(User? as_, Func<IServiceProvider, Task<T>> action)
    {
        _host.CurrentUser.Set(as_);
        using var scope = _host.Scope();
        return await action(scope.ServiceProvider);
    }

    private async Task RunAsync(User? as_, Func<IServiceProvider, Task> action)
    {
        _host.CurrentUser.Set(as_);
        using var scope = _host.Scope();
        await action(scope.ServiceProvider);
    }

    private Task<AdminCategoryDto> CreateCategory(User admin, string nameEn) =>
        Run(admin, sp => sp.GetRequiredService<ICatalogAdminService>().CreateCategoryAsync(
            new AdminCategoryUpsertRequest { NameEn = nameEn, NameMy = "ကဏ္ဍ" }, default));

    private Task<AdminCountryDto> CreateCountry(User admin, string code) =>
        Run(admin, sp => sp.GetRequiredService<ICatalogAdminService>().CreateCountryAsync(
            new AdminCountryUpsertRequest { Code = code, NameEn = "Thailand", NameMy = "ထိုင်း" }, default));

    private Task<BusinessDetailDto> CreateBusiness(User owner, string categoryId, string countryCode) =>
        Run(owner, sp => sp.GetRequiredService<IBusinessService>().CreateAsync(new CreateBusinessRequest
        {
            Name = "Test Shop",
            CategoryId = categoryId,
            CountryCode = countryCode,
            City = "Yangon"
        }, default));

    [Fact]
    public async Task Non_admin_cannot_manage_categories()
    {
        var member = await _host.AddUserAsync("member@x.com");

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => CreateCategory(member, "Cafes"));
        Assert.Equal(ErrorCodes.AdminRequired, ex.Code);
    }

    [Fact]
    public async Task Category_names_must_be_unique()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        await CreateCategory(admin, "Cafes");

        var dup = await Assert.ThrowsAsync<ConflictException>(() => CreateCategory(admin, "Cafes"));
        Assert.Equal(ErrorCodes.CategoryNameTaken, dup.Code);
    }

    [Fact]
    public async Task Category_in_use_cannot_be_deleted_but_unused_category_can()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var owner = await _host.AddUserAsync("owner@x.com");
        var used = await CreateCategory(admin, "Bakeries");
        var unused = await CreateCategory(admin, "Bars");
        await CreateBusiness(owner, used.Id, "MM");

        var conflict = await Assert.ThrowsAsync<ConflictException>(() => RunAsync(admin,
            sp => sp.GetRequiredService<ICatalogAdminService>().DeleteCategoryAsync(used.Id, default)));
        Assert.Equal(ErrorCodes.CategoryInUse, conflict.Code);

        await RunAsync(admin, sp => sp.GetRequiredService<ICatalogAdminService>().DeleteCategoryAsync(unused.Id, default));
        var remaining = await Run(admin, sp => sp.GetRequiredService<ICatalogAdminService>().GetCategoriesAsync(default));
        Assert.DoesNotContain(remaining, c => c.Id == unused.Id);
        Assert.Contains(remaining, c => c.Id == used.Id);
    }

    [Fact]
    public async Task Country_code_is_normalized_to_uppercase_and_unique()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);

        var thai = await CreateCountry(admin, "th");
        Assert.Equal("TH", thai.Code);

        var dup = await Assert.ThrowsAsync<ConflictException>(() => CreateCountry(admin, "TH"));
        Assert.Equal(ErrorCodes.CountryCodeTaken, dup.Code);
    }

    [Fact]
    public async Task Country_code_cannot_change_after_creation()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var thai = await CreateCountry(admin, "TH");

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => RunAsync(admin,
            sp => sp.GetRequiredService<ICatalogAdminService>().UpdateCountryAsync(thai.Id,
                new AdminCountryUpsertRequest { Code = "LA", NameEn = "Thailand", NameMy = "ထိုင်း", RowVersion = thai.RowVersion }, default)));
        Assert.Equal(ErrorCodes.CountryCodeLocked, ex.Code);
    }

    [Fact]
    public async Task Country_in_use_cannot_be_deleted()
    {
        var admin = await _host.AddUserAsync("admin@x.com", UserRole.Admin);
        var owner = await _host.AddUserAsync("owner@x.com");
        var countries = await Run(admin, sp => sp.GetRequiredService<ICatalogAdminService>().GetCountriesAsync(default));
        var myanmar = countries.Single(c => c.Code == "MM");
        await CreateBusiness(owner, _host.CategoryId, "MM");

        var conflict = await Assert.ThrowsAsync<ConflictException>(() => RunAsync(admin,
            sp => sp.GetRequiredService<ICatalogAdminService>().DeleteCountryAsync(myanmar.Id, default)));
        Assert.Equal(ErrorCodes.CountryInUse, conflict.Code);
    }
}
