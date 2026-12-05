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

    // Grouping by calendar day: the projection to a bare timestamp keeps the SQL portable between MySQL and SQLite.
    private static async Task<IReadOnlyList<DailyCount>> Count(IQueryable<DateTime> timestamps, CancellationToken ct)
    {
        var groups = await timestamps.GroupBy(t => t.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        return groups.Select(g => new DailyCount(g.Day, g.Count)).OrderBy(g => g.Date).ToList();
    }

    public async Task<IReadOnlyList<LabelValue>> GetBreakdownAsync(DashboardBreakdown breakdown, DateTime from, DateTime to, int limit, CancellationToken ct)
    {
        switch (breakdown)
        {
            case DashboardBreakdown.BusinessStatus:
            {
                var rows = await db.Businesses.AsNoTracking().GroupBy(b => b.Status)
                    .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
                return rows.OrderByDescending(r => r.Count).Select(r => new LabelValue(r.Key.ToString(), r.Count)).ToList();
            }
            case DashboardBreakdown.UserRole:
            {
                var rows = await db.Users.AsNoTracking().GroupBy(u => u.Role)
                    .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
                return rows.OrderByDescending(r => r.Count).Select(r => new LabelValue(r.Key.ToString(), r.Count)).ToList();
            }
            case DashboardBreakdown.BusinessCategory:
            {
                var rows = await db.Businesses.AsNoTracking().GroupBy(b => b.Category!.NameEn)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(r => r.Count).ThenBy(r => r.Key).Take(limit).ToListAsync(ct);
                return rows.Select(r => new LabelValue(r.Key, r.Count)).ToList();
            }
            case DashboardBreakdown.BusinessCountry:
            {
                var rows = await db.Businesses.AsNoTracking().GroupBy(b => b.CountryCode)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(r => r.Count).ThenBy(r => r.Key).Take(limit).ToListAsync(ct);
                return rows.Select(r => new LabelValue(r.Key, r.Count)).ToList();
            }
            case DashboardBreakdown.RatingStars:
            {
                var rows = await db.BusinessRatings.AsNoTracking().GroupBy(r => r.Rating)
                    .Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
                return rows.OrderBy(r => r.Key).Select(r => new LabelValue(r.Key.ToString(), r.Count)).ToList();
            }
            case DashboardBreakdown.ActivityPlatform:
            {
                var rows = await db.PageActivityLogs.AsNoTracking()
                    .Where(a => a.AccessedAt >= from && a.AccessedAt < to)
                    .GroupBy(a => a.Platform)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(r => r.Count).Take(limit).ToListAsync(ct);
                return rows.Select(r => new LabelValue(string.IsNullOrWhiteSpace(r.Key) ? "unknown" : r.Key, r.Count)).ToList();
            }
            case DashboardBreakdown.TopPages:
            {
                var rows = await db.PageActivityLogs.AsNoTracking()
                    .Where(a => a.AccessedAt >= from && a.AccessedAt < to)
                    .GroupBy(a => a.PageName)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .OrderByDescending(r => r.Count).ThenBy(r => r.Key).Take(limit).ToListAsync(ct);
                return rows.Select(r => new LabelValue(r.Key, r.Count)).ToList();
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(breakdown));
        }
    }
}
