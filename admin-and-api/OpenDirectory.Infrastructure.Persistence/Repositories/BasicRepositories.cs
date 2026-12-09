using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AppDbContext db, IObjectStorageUrlSigner signer) : IUserRepository
{
    public Task<User?> GetByIdAsync(string id, CancellationToken ct)
    {
        if (!IdGuard.IsValid(id)) return Task.FromResult<User?>(null);
        return db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct) =>
        string.IsNullOrEmpty(email) ? Task.FromResult<User?>(null) : db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<User?> GetByUsernameAsync(string username, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(u => u.Username == username, ct);

    public async Task<User?> GetByExternalLoginAsync(ExternalProvider provider, string providerKey, CancellationToken ct) =>
        await db.UserExternalLogins
            .Where(l => l.Provider == provider && l.ProviderKey == providerKey)
            .Select(l => l.User)
            .FirstOrDefaultAsync(ct);

    public void Add(User user) => db.Users.Add(user);

    public void AddExternalLogin(UserExternalLogin login) => db.UserExternalLogins.Add(login);

    public async Task<PagedResult<AdminUserDto>> SearchAsync(AdminUserQuery q, CancellationToken ct)
    {
        var query = db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(q.Search))
        {
            var search = q.Search.ToLowerInvariant();
            query = query.Where(u => u.Email.ToLower().Contains(search) || u.DisplayName.ToLower().Contains(search)
                || (u.Username != null && u.Username.Contains(search)));
        }
        if (q.IsActive.HasValue) query = query.Where(u => u.IsActive == q.IsActive.Value);
        if (q.Role.HasValue) query = query.Where(u => u.Role == q.Role.Value);
        if (q.Verification.HasValue) query = query.Where(u => u.VerificationStatus == q.Verification.Value);

        var total = await query.CountAsync(ct);
        // Verification requests are listed by when they were last touched (submitted / reviewed), newest first.
        var ordered = q.Verification.HasValue
            ? query.OrderByDescending(u => u.UpdatedAt).ThenBy(u => u.Id)
            : query.OrderByDescending(u => u.CreatedAt).ThenBy(u => u.Id);
        var users = await ordered
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .ToListAsync(ct);
        var items = users.Select(u => new AdminUserDto(u.Id, u.Email, u.DisplayName, signer.SignReadUrl(u.AvatarUrl), u.Role.ToString(),
                u.PreferredLanguage, u.IsActive, u.CreatedAt, u.LastLoginAt, u.RowVersion, u.Username, u.Phone, u.Address,
                u.VerificationStatus.ToString(), u.VerificationNote, signer.SignReadUrl(u.IdFrontImageUrl), signer.SignReadUrl(u.IdBackImageUrl),
                u.State, u.City, u.CountryCode, u.UpdatedAt))
            .ToList();
        return new PagedResult<AdminUserDto>(items, q.Page, q.PageSize, total);
    }
}

internal sealed class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
{
    public Task<RefreshToken?> GetByHashAsync(string hash, CancellationToken ct) =>
        db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

    public void Add(RefreshToken token) => db.RefreshTokens.Add(token);

    public Task RevokeAllForUserAsync(string userId, DateTime revokedAt, CancellationToken ct) =>
        RevokeAllForUserInternalAsync(userId, revokedAt, ct);

    private async Task RevokeAllForUserInternalAsync(string userId, DateTime revokedAt, CancellationToken ct)
    {
        if (!IdGuard.IsValid(userId)) return;

        var tokens = await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null).ToListAsync(ct);
        foreach (var token in tokens)
            token.RevokedAt = revokedAt;
        await db.SaveChangesAsync(ct);
    }
}

internal sealed class CatalogRepository(AppDbContext db) : ICatalogRepository
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking().Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.NameEn)
            .Select(c => new CategoryDto(c.Id, c.NameEn, c.NameMy, c.Icon))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CountryDto>> GetCountriesAsync(CancellationToken ct) =>
        await db.Countries.AsNoTracking().Where(c => c.IsActive)
            .OrderBy(c => c.NameEn)
            .Select(c => new CountryDto(c.Id, c.Code, c.NameEn, c.NameMy))
            .ToListAsync(ct);

    public Task<bool> CategoryExistsAsync(string id, CancellationToken ct) =>
        !IdGuard.IsValid(id)
            ? Task.FromResult(false)
            : db.Categories.AnyAsync(c => c.Id == id && c.IsActive, ct);

    public Task<bool> CountryExistsAsync(string code, CancellationToken ct) =>
        db.Countries.AnyAsync(c => c.Code == code && c.IsActive, ct);
}

internal sealed class CatalogAdminRepository(AppDbContext db) : ICatalogAdminRepository
{
    public async Task<IReadOnlyList<AdminCategoryDto>> ListCategoriesAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.SortOrder).ThenBy(c => c.NameEn)
            .Select(c => new AdminCategoryDto(c.Id, c.NameEn, c.NameMy, c.Icon, c.SortOrder, c.IsActive, c.RowVersion, c.UpdatedAt))
            .ToListAsync(ct);

    public Task<Category?> GetCategoryAsync(string id, CancellationToken ct) =>
        !IdGuard.IsValid(id)
            ? Task.FromResult<Category?>(null)
            : db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> CategoryNameTakenAsync(string nameEn, string? exceptId, CancellationToken ct)
    {
        var query = db.Categories.Where(c => c.NameEn == nameEn);
        if (exceptId is not null) query = query.Where(c => c.Id != exceptId);
        return query.AnyAsync(ct);
    }

    // Non-correlated checks only: Mongo cannot translate subqueries that reference the outer row.
    public Task<bool> CategoryInUseAsync(string id, CancellationToken ct) =>
        db.Businesses.AnyAsync(b => b.CategoryId == id, ct);

    public void AddCategory(Category category) => db.Categories.Add(category);

    public void RemoveCategory(Category category) => db.Categories.Remove(category);

    public async Task<IReadOnlyList<AdminCountryDto>> ListCountriesAsync(CancellationToken ct) =>
        await db.Countries.AsNoTracking()
            .OrderBy(c => c.NameEn)
            .Select(c => new AdminCountryDto(c.Id, c.Code, c.NameEn, c.NameMy, c.IsActive, c.RowVersion, c.UpdatedAt))
            .ToListAsync(ct);

    public Task<Country?> GetCountryAsync(string id, CancellationToken ct) =>
        !IdGuard.IsValid(id)
            ? Task.FromResult<Country?>(null)
            : db.Countries.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> CountryCodeTakenAsync(string code, CancellationToken ct) =>
        db.Countries.AnyAsync(c => c.Code == code, ct);

    public async Task<bool> CountryInUseAsync(string code, CancellationToken ct) =>
        await db.Businesses.AnyAsync(b => b.CountryCode == code, ct)
        || await db.Users.AnyAsync(u => u.CountryCode == code, ct);

    public void AddCountry(Country country) => db.Countries.Add(country);

    public void RemoveCountry(Country country) => db.Countries.Remove(country);
}

internal static class IdGuard
{
    public static bool IsValid(string? value) => !string.IsNullOrWhiteSpace(value) && ObjectId.TryParse(value, out _);
}

internal sealed class PageActivityRepository(IDbContextFactory<AppDbContext> factory) : IPageActivityRepository
{
    public async Task AddAsync(PageActivityLog log, CancellationToken ct)
    {
        await using var context = await factory.CreateDbContextAsync(ct);
        context.PageActivityLogs.Add(log);
        await context.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<ActivityLogDto>> SearchAsync(ActivityQuery q, CancellationToken ct)
    {
        await using var context = await factory.CreateDbContextAsync(ct);
        var logs = context.PageActivityLogs.AsNoTracking().AsQueryable();

        // Keep provider-safe date/platform filtering in the database, then perform text
        // search and user resolution in memory because MongoDB LINQ cannot translate
        // these join and case-normalization expressions.
        if (q.From.HasValue) logs = logs.Where(a => a.AccessedAt >= q.From.Value);
        if (q.To.HasValue) logs = logs.Where(a => a.AccessedAt < q.To.Value);
        if (!string.IsNullOrWhiteSpace(q.Platform))
            logs = logs.Where(a => a.Platform == q.Platform);

        var filtered = await logs.ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var search = q.Search.Trim();
            filtered = filtered.Where(a =>
                (a.PageName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                || (a.Path?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                || (a.DeviceId?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                || (a.IpAddress?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                || (a.QueryString?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var ordered = filtered
            .OrderByDescending(a => a.AccessedAt)
            .ThenBy(a => a.Id)
            .ToList();

        var total = ordered.Count;
        var pageLogs = ordered.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToList();
        var userIds = pageLogs.Where(a => !string.IsNullOrWhiteSpace(a.UserId))
            .Select(a => a.UserId!)
            .Distinct()
            .ToList();

        var usersById = new Dictionary<string, User>();
        foreach (var userId in userIds)
        {
            var user = await context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
            if (user is not null) usersById[userId] = user;
        }

        var items = pageLogs.Select(a => new ActivityLogDto(
            a.Id,
            a.UserId,
            a.UserId is not null && usersById.TryGetValue(a.UserId, out var user) ? user.Email : null,
            a.PageName,
            a.HttpMethod,
            a.Path,
            a.DeviceId,
            a.Platform,
            a.AppLanguage,
            a.IpAddress,
            a.AccessedAt)).ToList();

        return new PagedResult<ActivityLogDto>(items, q.Page, q.PageSize, total);
    }
}
