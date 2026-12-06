using FluentValidation;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Application.Services;

/// <summary>
/// Admin maintenance of the category and country lists. The business forms, the explore filters and the
/// country pickers all read these lists, so changes here are what users see. A row that is still referenced
/// cannot be deleted; the admin deactivates it instead, which removes it from the public lookups while keeping
/// existing references valid.
/// </summary>
public sealed class CatalogAdminService(
    ICatalogAdminRepository catalog,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<AdminCategoryUpsertRequest> categoryValidator,
    IValidator<AdminCountryUpsertRequest> countryValidator,
    ILogger<CatalogAdminService> logger) : ICatalogAdminService
{
    public async Task<IReadOnlyList<AdminCategoryDto>> GetCategoriesAsync(CancellationToken ct)
    {
        RequireAdmin();
        return await catalog.ListCategoriesAsync(ct);
    }

    public async Task<AdminCategoryDto> CreateCategoryAsync(AdminCategoryUpsertRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await categoryValidator.ValidateAndThrowAsync(request, ct);
        await EnsureCategoryNameFreeAsync(request.NameEn.Trim(), exceptId: null, ct);

        var category = new Category();
        ApplyCategory(category, request);
        catalog.AddCategory(category);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Category {CategoryId} created by {AdminId}", category.Id, adminId);
        return ToDto(category);
    }

    public async Task<AdminCategoryDto> UpdateCategoryAsync(string id, AdminCategoryUpsertRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await categoryValidator.ValidateAndThrowAsync(request, ct);
        var category = await catalog.GetCategoryAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.CategoryNotFound, "Category not found.");
        await EnsureCategoryNameFreeAsync(request.NameEn.Trim(), exceptId: id, ct);

        ApplyCategory(category, request);
        unitOfWork.SetExpectedRowVersion(category, request.RowVersion);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Category {CategoryId} updated by {AdminId}", id, adminId);
        return ToDto(category);
    }

    public async Task DeleteCategoryAsync(string id, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        var category = await catalog.GetCategoryAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.CategoryNotFound, "Category not found.");
        if (await catalog.CategoryInUseAsync(id, ct))
            throw new ConflictException(ErrorCodes.CategoryInUse, "Businesses still use this category. Deactivate it instead.");

        catalog.RemoveCategory(category);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Category {CategoryId} deleted by {AdminId}", id, adminId);
    }

    public async Task<IReadOnlyList<AdminCountryDto>> GetCountriesAsync(CancellationToken ct)
    {
        RequireAdmin();
        return await catalog.ListCountriesAsync(ct);
    }

    public async Task<AdminCountryDto> CreateCountryAsync(AdminCountryUpsertRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await countryValidator.ValidateAndThrowAsync(request, ct);

        var code = NormalizeCode(request.Code);
        if (await catalog.CountryCodeTakenAsync(code, ct))
            throw new ConflictException(ErrorCodes.CountryCodeTaken, "A country with this code already exists.");

        var country = new Country { Code = code };
        ApplyCountry(country, request);
        catalog.AddCountry(country);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Country {CountryId} created by {AdminId}", country.Id, adminId);
        return ToDto(country);
    }

    public async Task<AdminCountryDto> UpdateCountryAsync(string id, AdminCountryUpsertRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await countryValidator.ValidateAndThrowAsync(request, ct);
        var country = await catalog.GetCountryAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.CountryNotFound, "Country not found.");

        // Businesses and users store the code itself, so it cannot change once the country exists.
        if (!string.Equals(NormalizeCode(request.Code), country.Code, StringComparison.Ordinal))
            throw new BusinessRuleException(ErrorCodes.CountryCodeLocked, "The country code cannot be changed after it is created.");

        ApplyCountry(country, request);
        unitOfWork.SetExpectedRowVersion(country, request.RowVersion);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Country {CountryId} updated by {AdminId}", id, adminId);
        return ToDto(country);
    }

    public async Task DeleteCountryAsync(string id, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        var country = await catalog.GetCountryAsync(id, ct)
            ?? throw new NotFoundException(ErrorCodes.CountryNotFound, "Country not found.");
        if (await catalog.CountryInUseAsync(country.Code, ct))
            throw new ConflictException(ErrorCodes.CountryInUse, "Businesses or users still use this country. Deactivate it instead.");

        catalog.RemoveCountry(country);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Country {CountryId} deleted by {AdminId}", id, adminId);
    }

    private async Task EnsureCategoryNameFreeAsync(string nameEn, string? exceptId, CancellationToken ct)
    {
        if (await catalog.CategoryNameTakenAsync(nameEn, exceptId, ct))
            throw new ConflictException(ErrorCodes.CategoryNameTaken, "A category with this English name already exists.");
    }

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();

    private static void ApplyCategory(Category category, AdminCategoryUpsertRequest request)
    {
        category.NameEn = request.NameEn.Trim();
        category.NameMy = request.NameMy.Trim();
        category.Icon = request.Icon.NullIfBlank();
        category.SortOrder = request.SortOrder;
        category.IsActive = request.IsActive;
    }

    private static void ApplyCountry(Country country, AdminCountryUpsertRequest request)
    {
        country.NameEn = request.NameEn.Trim();
        country.NameMy = request.NameMy.Trim();
        country.IsActive = request.IsActive;
    }

    private static AdminCategoryDto ToDto(Category category) =>
        new(category.Id, category.NameEn, category.NameMy, category.Icon, category.SortOrder,
            category.IsActive, category.RowVersion, category.UpdatedAt);

    private static AdminCountryDto ToDto(Country country) =>
        new(country.Id, country.Code, country.NameEn, country.NameMy, country.IsActive,
            country.RowVersion, country.UpdatedAt);

    private string RequireAdmin()
    {
        if (currentUser.UserId is not { } id)
            throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
        if (!currentUser.IsAdmin)
            throw new ForbiddenException(ErrorCodes.AdminRequired, "Administrator access is required.");
        return id;
    }
}
