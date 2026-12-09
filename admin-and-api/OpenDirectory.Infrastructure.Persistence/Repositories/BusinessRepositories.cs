using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Application.Queries;

namespace OpenDirectory.Infrastructure.Persistence.Repositories;

internal sealed class BusinessRepository(AppDbContext db, IObjectStorageUrlSigner objectStorageUrlSigner) : IBusinessRepository
{
    public Task<Business?> GetByIdAsync(string id, CancellationToken ct)
    {
        if (!IsValidId(id)) return Task.FromResult<Business?>(null);
        return db.Businesses.FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public void Add(Business business) => db.Businesses.Add(business);

    public void Remove(Business business) => db.Businesses.Remove(business);

    public async Task<PagedResult<BusinessSummaryDto>> SearchAsync(BusinessQuery q, CancellationToken ct)
    {
        var query = db.Businesses.AsNoTracking().AsQueryable();

        if (q.Status.HasValue) query = query.Where(b => b.Status == q.Status.Value);
        if (!string.IsNullOrEmpty(q.OwnerUserId))
        {
            if (!IsValidId(q.OwnerUserId)) return EmptyPage(q.Page, q.PageSize);
            query = query.Where(b => b.OwnerUserId == q.OwnerUserId);
        }
        if (!string.IsNullOrEmpty(q.FavoriteOfUserId))
        {
            if (!IsValidId(q.FavoriteOfUserId)) return EmptyPage(q.Page, q.PageSize);
            // The MongoDB provider cannot translate a correlated subquery across collections,
            // so resolve the user's favorite business IDs first and filter with Contains (translated to $in).
            var favoritedIds = await db.BusinessFavorites.AsNoTracking()
                .Where(f => f.UserId == q.FavoriteOfUserId)
                .Select(f => f.BusinessId)
                .ToListAsync(ct);
            if (favoritedIds.Count == 0) return EmptyPage(q.Page, q.PageSize);
            query = query.Where(b => favoritedIds.Contains(b.Id));
        }
        if (!string.IsNullOrEmpty(q.CategoryId))
        {
            if (!IsValidId(q.CategoryId)) return EmptyPage(q.Page, q.PageSize);
            query = query.Where(b => b.CategoryId == q.CategoryId);
        }
        if (!string.IsNullOrEmpty(q.CountryCode)) query = query.Where(b => b.CountryCode == q.CountryCode);
        if (!string.IsNullOrEmpty(q.City)) query = query.Where(b => b.City == q.City);
        if (q.MinRating.HasValue) query = query.Where(b => b.RatingAvg >= q.MinRating.Value);
        if (!string.IsNullOrEmpty(q.Search))
        {
            var search = q.Search.ToLowerInvariant();
            query = query.Where(b => b.Name.ToLower().Contains(search)
                || (b.Description != null && b.Description.ToLower().Contains(search))
                || (b.City != null && b.City.ToLower().Contains(search)));
        }

        var ordered = q.Sort switch
        {
            BusinessSort.TopRated => query.OrderByDescending(b => b.RatingAvg).ThenByDescending(b => b.RatingCount),
            BusinessSort.MostLiked => query.OrderByDescending(b => b.LikeCount),
            BusinessSort.Name => query.OrderBy(b => b.Name),
            _ => query.OrderByDescending(b => b.CreatedAt)
        };

        var viewer = IsValidId(q.ViewerUserId) ? q.ViewerUserId : null;
        var total = await query.CountAsync(ct);
        var pageItems = await ordered.ThenBy(b => b.Id)
            .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)
            .Select(b => new
            {
                b.Id,
                b.Name,
                b.LocalName,
                b.CategoryId,
                CategoryNameEn = b.Category!.NameEn,
                CategoryNameMy = b.Category.NameMy,
                b.City,
                b.CountryCode,
                b.BannerImageUrl,
                b.LogoImageUrl,
                b.RatingAvg,
                b.RatingCount,
                b.LikeCount,
                Status = b.Status.ToString()
            })
            .ToListAsync(ct);

        if (pageItems.Count == 0)
            return new PagedResult<BusinessSummaryDto>([], q.Page, q.PageSize, total);

        var likedBusinessIds = new HashSet<string>();
        var favoriteBusinessIds = new HashSet<string>();

        if (viewer is not null)
        {
            var pageBusinessIds = pageItems.Select(b => b.Id).ToList();

            likedBusinessIds = (await db.BusinessLikes.AsNoTracking()
                .Where(l => l.UserId == viewer && pageBusinessIds.Contains(l.BusinessId))
                .Select(l => l.BusinessId)
                .ToListAsync(ct))
                .ToHashSet();

            favoriteBusinessIds = (await db.BusinessFavorites.AsNoTracking()
                .Where(f => f.UserId == viewer && pageBusinessIds.Contains(f.BusinessId))
                .Select(f => f.BusinessId)
                .ToListAsync(ct))
                .ToHashSet();
        }

        var items = pageItems.Select(b => new BusinessSummaryDto(
            b.Id,
            b.Name,
            b.LocalName,
            b.CategoryId,
            b.CategoryNameEn,
            b.CategoryNameMy,
            b.City,
            b.CountryCode,
            objectStorageUrlSigner.SignReadUrl(b.BannerImageUrl),
            objectStorageUrlSigner.SignReadUrl(b.LogoImageUrl),
            b.RatingAvg,
            b.RatingCount,
            b.LikeCount,
            b.Status,
            likedBusinessIds.Contains(b.Id),
            favoriteBusinessIds.Contains(b.Id)))
            .ToList();

        return new PagedResult<BusinessSummaryDto>(items, q.Page, q.PageSize, total);
    }

    public async Task<BusinessDetailDto?> GetDetailAsync(string id, string? viewerUserId, CancellationToken ct)
    {
        if (!IsValidId(id)) return null;

        var detail = await db.Businesses.AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new BusinessDetailDto(
                b.Id, b.OwnerUserId, b.Name, b.LocalName, b.CategoryId, b.Category!.NameEn, b.Category.NameMy, b.Description, b.Phone, b.ViberUrl, b.TelegramUrl, b.WhatsAppUrl, b.LineUrl,
                b.Email, b.Website, b.FacebookUrl, b.InstagramUrl, b.TiktokUrl, b.YoutubeUrl, b.Address, b.City, b.State, b.CountryCode, b.MapLocationUrl, b.BannerImageUrl, b.LogoImageUrl, b.GalleryImageUrls,
                b.Status.ToString(), b.LikeCount, b.FavoriteCount, b.RatingCount, b.RatingAvg,
                false,
                false,
                null,
                null,
                b.CreatedAt, b.RowVersion))
            .FirstOrDefaultAsync(ct);

        if (detail is null)
            return null;

        detail = detail with
        {
            BannerImageUrl = objectStorageUrlSigner.SignReadUrl(detail.BannerImageUrl),
            LogoImageUrl = objectStorageUrlSigner.SignReadUrl(detail.LogoImageUrl),
            GalleryImageUrls = detail.GalleryImageUrls
                .Select(objectStorageUrlSigner.SignReadUrl)
                .Where(url => !string.IsNullOrWhiteSpace(url))
                .Select(url => url!)
                .ToList()
        };

        if (!IsValidId(viewerUserId))
            return detail;

        var viewer = viewerUserId;
        var isLiked = await db.BusinessLikes.AsNoTracking().AnyAsync(l => l.BusinessId == id && l.UserId == viewer, ct);
        var isFavorite = await db.BusinessFavorites.AsNoTracking().AnyAsync(f => f.BusinessId == id && f.UserId == viewer, ct);
        var myRating = await db.BusinessRatings.AsNoTracking()
            .Where(r => r.BusinessId == id && r.UserId == viewer)
            .Select(r => new { r.Rating, r.Comment })
            .FirstOrDefaultAsync(ct);

        return detail with
        {
            IsLiked = isLiked,
            IsFavorite = isFavorite,
            MyRating = myRating?.Rating,
            MyComment = myRating?.Comment
        };
    }

    private static bool IsValidId(string? value) => !string.IsNullOrWhiteSpace(value) && ObjectId.TryParse(value, out _);

    private static PagedResult<BusinessSummaryDto> EmptyPage(int page, int pageSize) => new([], page, pageSize, 0);

}

internal sealed class ClaimRepository(AppDbContext db, IObjectStorageUrlSigner signer) : IClaimRepository
{
    public Task<BusinessClaim?> GetByIdAsync(string id, CancellationToken ct) =>
        !IsValidId(id) ? Task.FromResult<BusinessClaim?>(null) : db.BusinessClaims.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<BusinessClaim?> FindPendingAsync(string businessId, string userId, CancellationToken ct) =>
        !IsValidId(businessId) || !IsValidId(userId)
            ? Task.FromResult<BusinessClaim?>(null)
            : db.BusinessClaims.FirstOrDefaultAsync(
                c => c.BusinessId == businessId && c.UserId == userId && c.Status == ClaimStatus.Pending, ct);

    public async Task<IReadOnlyList<BusinessClaim>> GetPendingForBusinessAsync(string businessId, CancellationToken ct) =>
        !IsValidId(businessId)
            ? []
            : await db.BusinessClaims.Where(c => c.BusinessId == businessId && c.Status == ClaimStatus.Pending).ToListAsync(ct);

    public void Add(BusinessClaim claim) => db.BusinessClaims.Add(claim);

    public async Task<ClaimDto?> GetDtoAsync(string id, CancellationToken ct)
    {
        if (!IsValidId(id)) return null;
        var rows = await Project(db.BusinessClaims.AsNoTracking().Where(c => c.Id == id)).ToListAsync(ct);
        return rows.Count == 0 ? null : ToDto(rows[0]);
    }

    public async Task<PagedResult<ClaimDto>> SearchAsync(ClaimQuery q, CancellationToken ct)
    {
        var query = db.BusinessClaims.AsNoTracking().AsQueryable();
        if (q.Status.HasValue) query = query.Where(c => c.Status == q.Status.Value);
        if (!string.IsNullOrEmpty(q.UserId))
        {
            if (!IsValidId(q.UserId)) return new PagedResult<ClaimDto>([], q.Page, q.PageSize, 0);
            query = query.Where(c => c.UserId == q.UserId);
        }
        if (!string.IsNullOrEmpty(q.Search))
        {
            var search = q.Search.ToLowerInvariant();
            query = query.Where(c => c.Business!.Name.ToLower().Contains(search) || c.User!.DisplayName.ToLower().Contains(search));
        }

        var total = await query.CountAsync(ct);
        var rows = await Project(query.OrderByDescending(c => c.CreatedAt).ThenBy(c => c.Id)
                .Skip((q.Page - 1) * q.PageSize).Take(q.PageSize))
            .ToListAsync(ct);
        return new PagedResult<ClaimDto>(rows.Select(ToDto).ToList(), q.Page, q.PageSize, total);
    }

    private sealed record ClaimRow(
        string Id, string BusinessId, string BusinessName, string? BusinessLogo, string UserId, string UserDisplayName,
        string UserEmail, string Status, string? Notes, List<string> DocumentUrls, string? ReviewNote,
        DateTime CreatedAt, DateTime UpdatedAt, DateTime? ReviewedAt, int RowVersion,
        string? LegalName, string? ContactPhone, string? ContactEmail);

    private static IQueryable<ClaimRow> Project(IQueryable<BusinessClaim> claims) =>
        claims.Select(c => new ClaimRow(
            c.Id, c.BusinessId, c.Business!.Name, c.Business.LogoImageUrl, c.UserId, c.User!.DisplayName, c.User.Email,
            c.Status.ToString(), c.Notes, c.DocumentUrls, c.ReviewNote, c.CreatedAt, c.UpdatedAt, c.ReviewedAt, c.RowVersion,
            c.LegalName, c.ContactPhone, c.ContactEmail));

    private ClaimDto ToDto(ClaimRow r) =>
        new(r.Id, r.BusinessId, r.BusinessName, signer.SignReadUrl(r.BusinessLogo), r.UserId, r.UserDisplayName, r.UserEmail,
            r.Status, r.Notes,
            r.DocumentUrls.Select(signer.SignReadUrl).Where(u => !string.IsNullOrWhiteSpace(u)).Select(u => u!).ToList(),
            r.ReviewNote, r.CreatedAt, r.UpdatedAt, r.ReviewedAt, r.RowVersion,
            LegalName: r.LegalName, ContactPhone: r.ContactPhone, ContactEmail: r.ContactEmail);

    private static bool IsValidId(string? value) => !string.IsNullOrWhiteSpace(value) && ObjectId.TryParse(value, out _);
}

internal sealed class EngagementRepository(AppDbContext db, IObjectStorageUrlSigner signer) : IEngagementRepository
{
    public Task<BusinessLike?> FindLikeAsync(string businessId, string userId, CancellationToken ct)
    {
        if (!IsValidId(businessId) || !IsValidId(userId)) return Task.FromResult<BusinessLike?>(null);
        return db.BusinessLikes.FirstOrDefaultAsync(l => l.BusinessId == businessId && l.UserId == userId, ct);
    }

    public Task<BusinessFavorite?> FindFavoriteAsync(string businessId, string userId, CancellationToken ct)
    {
        if (!IsValidId(businessId) || !IsValidId(userId)) return Task.FromResult<BusinessFavorite?>(null);
        return db.BusinessFavorites.FirstOrDefaultAsync(f => f.BusinessId == businessId && f.UserId == userId, ct);
    }

    public Task<BusinessRating?> FindRatingAsync(string businessId, string userId, CancellationToken ct)
    {
        if (!IsValidId(businessId) || !IsValidId(userId)) return Task.FromResult<BusinessRating?>(null);
        return db.BusinessRatings.FirstOrDefaultAsync(r => r.BusinessId == businessId && r.UserId == userId, ct);
    }

    public void Add(BusinessLike like) => db.BusinessLikes.Add(like);
    public void Add(BusinessFavorite favorite) => db.BusinessFavorites.Add(favorite);
    public void Add(BusinessRating rating) => db.BusinessRatings.Add(rating);
    public void Remove(BusinessLike like) => db.BusinessLikes.Remove(like);
    public void Remove(BusinessFavorite favorite) => db.BusinessFavorites.Remove(favorite);
    public void Remove(BusinessRating rating) => db.BusinessRatings.Remove(rating);

    public Task AdjustLikeCountAsync(string businessId, int delta, CancellationToken ct) =>
        AdjustLikeCountInternalAsync(businessId, delta, ct);

    public Task AdjustFavoriteCountAsync(string businessId, int delta, CancellationToken ct) =>
        AdjustFavoriteCountInternalAsync(businessId, delta, ct);

    public async Task RecalculateRatingAsync(string businessId, CancellationToken ct)
    {
        if (!IsValidId(businessId)) return;

        // The MongoDB provider cannot translate GroupBy aggregates, so the (small) list of ratings is summed in memory.
        var ratings = await db.BusinessRatings.AsNoTracking()
            .Where(r => r.BusinessId == businessId)
            .Select(r => r.Rating)
            .ToListAsync(ct);

        var count = ratings.Count;
        var avg = count == 0 ? 0d : Math.Round(ratings.Average(r => (double)r), 2);
        var business = await db.Businesses.FirstOrDefaultAsync(b => b.Id == businessId, ct);
        if (business is null) return;
        business.RatingCount = count;
        business.RatingAvg = avg;
        await db.SaveChangesAsync(ct);
    }

    public async Task<BusinessEngagementDto?> GetEngagementAsync(string businessId, string? userId, CancellationToken ct)
    {
        if (!IsValidId(businessId)) return null;

        var baseData = await db.Businesses.AsNoTracking()
            .Where(b => b.Id == businessId)
            .Select(b => new { b.LikeCount, b.FavoriteCount, b.RatingCount, b.RatingAvg })
            .FirstOrDefaultAsync(ct);

        if (baseData is null)
            return null;

        if (!IsValidId(userId))
            return new BusinessEngagementDto(baseData.LikeCount, baseData.FavoriteCount, baseData.RatingCount, baseData.RatingAvg, false, false, null, null);

        var viewer = userId;
        var isLiked = await db.BusinessLikes.AsNoTracking().AnyAsync(l => l.BusinessId == businessId && l.UserId == viewer, ct);
        var isFavorite = await db.BusinessFavorites.AsNoTracking().AnyAsync(f => f.BusinessId == businessId && f.UserId == viewer, ct);
        var myRating = await db.BusinessRatings.AsNoTracking()
            .Where(r => r.BusinessId == businessId && r.UserId == viewer)
            .Select(r => new { r.Rating, r.Comment })
            .FirstOrDefaultAsync(ct);

        return new BusinessEngagementDto(
            baseData.LikeCount,
            baseData.FavoriteCount,
            baseData.RatingCount,
            baseData.RatingAvg,
            isLiked,
            isFavorite,
            myRating?.Rating,
            myRating?.Comment);
    }

    public async Task<PagedResult<RatingDto>> GetRatingsAsync(string businessId, int page, int pageSize, CancellationToken ct)
    {
        if (!IsValidId(businessId)) return new PagedResult<RatingDto>([], page, pageSize, 0);

        var query = db.BusinessRatings.AsNoTracking().Where(r => r.BusinessId == businessId);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(r => r.UpdatedAt).ThenBy(r => r.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(r => new RatingDto(r.Id, r.UserId, r.User!.DisplayName, r.User.AvatarUrl, r.Rating, r.Comment, r.CreatedAt, r.UpdatedAt))
            .ToListAsync(ct);
        items = items.Select(r => r with { UserAvatarUrl = signer.SignReadUrl(r.UserAvatarUrl) }).ToList();
        return new PagedResult<RatingDto>(items, page, pageSize, total);
    }

    public Task<BusinessRating?> GetRatingAsync(string ratingId, CancellationToken ct)
    {
        if (!IsValidId(ratingId)) return Task.FromResult<BusinessRating?>(null);
        return db.BusinessRatings.FirstOrDefaultAsync(r => r.Id == ratingId, ct);
    }

    public Task<RatingReport?> FindRatingReportAsync(string ratingId, string reporterUserId, CancellationToken ct)
    {
        if (!IsValidId(ratingId) || !IsValidId(reporterUserId)) return Task.FromResult<RatingReport?>(null);
        return db.RatingReports.FirstOrDefaultAsync(r => r.RatingId == ratingId && r.ReporterUserId == reporterUserId, ct);
    }

    public Task<RatingReport?> GetRatingReportAsync(string id, CancellationToken ct)
    {
        if (!IsValidId(id)) return Task.FromResult<RatingReport?>(null);
        return db.RatingReports.FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public void Add(RatingReport report) => db.RatingReports.Add(report);

    public async Task<PagedResult<AdminRatingReportDto>> SearchRatingReportsAsync(AdminRatingReportQuery query, CancellationToken ct)
    {
        var reportsQuery = db.RatingReports.AsNoTracking();
        if (query.Status.HasValue)
            reportsQuery = reportsQuery.Where(r => r.Status == query.Status.Value);

        var reports = await reportsQuery.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id).ToListAsync(ct);
        var items = new List<AdminRatingReportDto>();

        foreach (var report in reports)
        {
            var rating = await db.BusinessRatings.AsNoTracking().FirstOrDefaultAsync(r => r.Id == report.RatingId, ct);
            if (rating is null) continue;
            var business = await db.Businesses.AsNoTracking().FirstOrDefaultAsync(b => b.Id == rating.BusinessId, ct);
            var ratingUser = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == rating.UserId, ct);
            var reporter = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == report.ReporterUserId, ct);

            var dto = new AdminRatingReportDto(
                report.Id, rating.Id, rating.BusinessId, business?.Name ?? "Unknown business",
                rating.UserId, ratingUser?.DisplayName ?? "Unknown user", rating.Rating, rating.Comment,
                report.ReporterUserId, reporter?.DisplayName ?? "Unknown user", report.Reason,
                report.Status.ToString(), report.CreatedAt, report.ReviewedAt, report.RowVersion);

            var needle = query.Search?.Trim();
            if (!string.IsNullOrWhiteSpace(needle) &&
                !dto.BusinessName.Contains(needle, StringComparison.OrdinalIgnoreCase) &&
                !dto.RatingUserDisplayName.Contains(needle, StringComparison.OrdinalIgnoreCase) &&
                !dto.ReporterDisplayName.Contains(needle, StringComparison.OrdinalIgnoreCase) &&
                !(dto.Comment?.Contains(needle, StringComparison.OrdinalIgnoreCase) ?? false))
                continue;

            items.Add(dto);
        }

        var total = items.Count;
        var paged = items.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();
        return new PagedResult<AdminRatingReportDto>(paged, query.Page, query.PageSize, total);
    }

    private async Task AdjustLikeCountInternalAsync(string businessId, int delta, CancellationToken ct)
    {
        if (!IsValidId(businessId)) return;

        var business = await db.Businesses.FirstOrDefaultAsync(b => b.Id == businessId, ct);
        if (business is null) return;
        business.LikeCount = Math.Max(0, business.LikeCount + delta);
        await db.SaveChangesAsync(ct);
    }

    private async Task AdjustFavoriteCountInternalAsync(string businessId, int delta, CancellationToken ct)
    {
        if (!IsValidId(businessId)) return;

        var business = await db.Businesses.FirstOrDefaultAsync(b => b.Id == businessId, ct);
        if (business is null) return;
        business.FavoriteCount = Math.Max(0, business.FavoriteCount + delta);
        await db.SaveChangesAsync(ct);
    }

    private static bool IsValidId(string? value) => !string.IsNullOrWhiteSpace(value) && ObjectId.TryParse(value, out _);
}
