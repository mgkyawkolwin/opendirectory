using Microsoft.EntityFrameworkCore;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Infrastructure.Persistence.Repositories;

internal sealed class DashboardRepository(AppDbContext db) : IDashboardRepository
{
    public async Task<DashboardKpis> GetKpisAsync(DateTime previousFrom, DateTime from, DateTime to, CancellationToken ct)
    {
        var users = db.Users.AsNoTracking();
        var businesses = db.Businesses.AsNoTracking();
        var views = db.PageActivityLogs.AsNoTracking();

        var totalUsers = await users.CountAsync(ct);
        var activeUsers = await users.CountAsync(u => u.IsActive, ct);
        var newUsers = await users.CountAsync(u => u.CreatedAt >= from && u.CreatedAt < to, ct);
        var newUsersPrevious = await users.CountAsync(u => u.CreatedAt >= previousFrom && u.CreatedAt < from, ct);

        var totalBusinesses = await businesses.CountAsync(ct);
        var pending = await businesses.CountAsync(b => b.Status == BusinessStatus.Pending, ct);
        var newBusinesses = await businesses.CountAsync(b => b.CreatedAt >= from && b.CreatedAt < to, ct);
        var newBusinessesPrevious = await businesses.CountAsync(b => b.CreatedAt >= previousFrom && b.CreatedAt < from, ct);

        var totalLikes = await db.BusinessLikes.AsNoTracking().CountAsync(ct);
        var totalFavorites = await db.BusinessFavorites.AsNoTracking().CountAsync(ct);
        var totalRatings = await db.BusinessRatings.AsNoTracking().CountAsync(ct);
        var averageRating = await db.BusinessRatings.AsNoTracking().AverageAsync(r => (double?)r.Rating, ct) ?? 0d;

        var pageViews = await views.CountAsync(a => a.AccessedAt >= from && a.AccessedAt < to, ct);
        var pageViewsPrevious = await views.CountAsync(a => a.AccessedAt >= previousFrom && a.AccessedAt < from, ct);
        var activeVisitors = await views
            .Where(a => a.AccessedAt >= from && a.AccessedAt < to && a.UserId != null)
            .Select(a => a.UserId).Distinct().CountAsync(ct);
        var uniqueDevices = await views
            .Where(a => a.AccessedAt >= from && a.AccessedAt < to && a.DeviceId != null)
            .Select(a => a.DeviceId).Distinct().CountAsync(ct);

        return new DashboardKpis(
            totalUsers, activeUsers, newUsers, newUsersPrevious,
            totalBusinesses, pending, newBusinesses, newBusinessesPrevious,
            totalLikes, totalFavorites, totalRatings, Math.Round(averageRating, 2),
            pageViews, pageViewsPrevious, activeVisitors, uniqueDevices);
    }

    public async Task<IReadOnlyList<DailyCount>> GetDailyCountsAsync(DashboardSeries series, DateTime from, DateTime to, CancellationToken ct)
    {
        var rows = series switch
        {
            DashboardSeries.NewUsers => await Count(db.Users.Where(x => x.CreatedAt >= from && x.CreatedAt < to).Select(x => x.CreatedAt), ct),
            DashboardSeries.NewBusinesses => await Count(db.Businesses.Where(x => x.CreatedAt >= from && x.CreatedAt < to).Select(x => x.CreatedAt), ct),
            DashboardSeries.NewRatings => await Count(db.BusinessRatings.Where(x => x.CreatedAt >= from && x.CreatedAt < to).Select(x => x.CreatedAt), ct),
            DashboardSeries.PageViews => await Count(db.PageActivityLogs.Where(x => x.AccessedAt >= from && x.AccessedAt < to).Select(x => x.AccessedAt), ct),
            _ => throw new ArgumentOutOfRangeException(nameof(series))
        };
        return rows;
    }

    // MongoDB cannot translate GroupBy on DateTime.Date, so only the bare timestamps are fetched and grouped by calendar day in memory.
    private static async Task<IReadOnlyList<DailyCount>> Count(IQueryable<DateTime> timestamps, CancellationToken ct)
    {
        var stamps = await timestamps.ToListAsync(ct);
        return stamps.GroupBy(t => t.Date)
            .Select(g => new DailyCount(g.Key, g.Count()))
            .OrderBy(g => g.Date)
            .ToList();
    }

    // MongoDB cannot translate GroupBy + Count here, so only the grouped column is fetched and counted in memory.
    private static async Task<IReadOnlyList<(TKey Key, int Count)>> CountByAsync<TKey>(IQueryable<TKey> keys, CancellationToken ct)
    {
        var values = await keys.ToListAsync(ct);
        return values.GroupBy(v => v).Select(g => (Key: g.Key, Count: g.Count())).ToList();
    }

    public async Task<IReadOnlyList<LabelValue>> GetBreakdownAsync(DashboardBreakdown breakdown, DateTime from, DateTime to, int limit, CancellationToken ct)
    {
        switch (breakdown)
        {
            case DashboardBreakdown.BusinessStatus:
            {
                var rows = await CountByAsync(db.Businesses.AsNoTracking().Select(b => b.Status), ct);
                return rows.OrderByDescending(r => r.Count).Select(r => new LabelValue(r.Key.ToString(), r.Count)).ToList();
            }
            case DashboardBreakdown.UserRole:
            {
                var rows = await CountByAsync(db.Users.AsNoTracking().Select(u => u.Role), ct);
                return rows.OrderByDescending(r => r.Count).Select(r => new LabelValue(r.Key.ToString(), r.Count)).ToList();
            }
            case DashboardBreakdown.BusinessCategory:
            {
                // Fetch only the foreign keys and count in memory, then resolve category names in a second query.
                var counts = (await CountByAsync(db.Businesses.AsNoTracking().Select(b => b.CategoryId), ct))
                    .Select(c => new { CategoryId = c.Key, c.Count })
                    .ToList();
                var ids = counts.Select(c => c.CategoryId).ToList();
                var names = await db.Categories.AsNoTracking().Where(c => ids.Contains(c.Id))
                    .Select(c => new { c.Id, c.NameEn })
                    .ToListAsync(ct);
                var nameById = names.ToDictionary(c => c.Id, c => c.NameEn);
                return counts
                    .Select(c => (Name: nameById.TryGetValue(c.CategoryId, out var name) ? name : "Unknown", c.Count))
                    .OrderByDescending(x => x.Count).ThenBy(x => x.Name)
                    .Take(limit)
                    .Select(x => new LabelValue(x.Name, x.Count))
                    .ToList();
            }
            case DashboardBreakdown.BusinessCountry:
            {
                var rows = await CountByAsync(db.Businesses.AsNoTracking().Select(b => b.CountryCode), ct);
                return rows.OrderByDescending(r => r.Count).ThenBy(r => r.Key).Take(limit)
                    .Select(r => new LabelValue(r.Key, r.Count)).ToList();
            }
            case DashboardBreakdown.RatingStars:
            {
                var rows = await CountByAsync(db.BusinessRatings.AsNoTracking().Select(r => r.Rating), ct);
                return rows.OrderBy(r => r.Key).Select(r => new LabelValue(r.Key.ToString(), r.Count)).ToList();
            }
            case DashboardBreakdown.ActivityPlatform:
            {
                var rows = await CountByAsync(db.PageActivityLogs.AsNoTracking()
                    .Where(a => a.AccessedAt >= from && a.AccessedAt < to)
                    .Select(a => a.Platform), ct);
                return rows.OrderByDescending(r => r.Count).Take(limit)
                    .Select(r => new LabelValue(string.IsNullOrWhiteSpace(r.Key) ? "unknown" : r.Key, r.Count)).ToList();
            }
            case DashboardBreakdown.TopPages:
            {
                var rows = await CountByAsync(db.PageActivityLogs.AsNoTracking()
                    .Where(a => a.AccessedAt >= from && a.AccessedAt < to)
                    .Select(a => a.PageName), ct);
                return rows.OrderByDescending(r => r.Count).ThenBy(r => r.Key).Take(limit)
                    .Select(r => new LabelValue(r.Key, r.Count)).ToList();
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(breakdown));
        }
    }
}
