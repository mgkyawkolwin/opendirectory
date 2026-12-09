using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Domain.Entities;

namespace OpenDirectory.Infrastructure.Persistence.Repositories;

internal sealed class BusinessReportRepository(AppDbContext db) : IBusinessReportRepository
{
    public void Add(BusinessReport report) => db.BusinessReports.Add(report);

    public Task<BusinessReport?> GetByIdAsync(string id, CancellationToken ct)
    {
        if (!IsValidId(id)) return Task.FromResult<BusinessReport?>(null);
        return db.BusinessReports.FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public void Remove(BusinessReport report) => db.BusinessReports.Remove(report);

    public async Task<PagedResult<AdminBusinessReportDto>> SearchAsync(AdminBusinessReportQuery query, CancellationToken ct)
    {
        var reportsQuery = db.BusinessReports.AsNoTracking().AsQueryable();
        if (query.Status.HasValue)
            reportsQuery = reportsQuery.Where(r => r.Status == query.Status.Value);
        if (query.ReportType.HasValue)
            reportsQuery = reportsQuery.Where(r => r.ReportType == query.ReportType.Value);

        var reports = await reportsQuery.ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            reports = reports.Where(r =>
                (r.Name?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.Email?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.Phone?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                || (r.Message?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        }

        var ordered = reports.OrderByDescending(r => r.CreatedAt).ThenBy(r => r.Id).ToList();
        var total = ordered.Count;
        var page = ordered.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToList();
        var items = new List<AdminBusinessReportDto>();

        foreach (var report in page)
        {
            var business = await db.Businesses.AsNoTracking().FirstOrDefaultAsync(b => b.Id == report.BusinessId, ct);
            var reporter = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == report.UserId, ct);

            var matchesSearch = string.IsNullOrWhiteSpace(query.Search)
                || (business?.Name.Contains(query.Search.Trim(), StringComparison.OrdinalIgnoreCase) ?? false)
                || (reporter?.DisplayName.Contains(query.Search.Trim(), StringComparison.OrdinalIgnoreCase) ?? false);
            if (!matchesSearch) continue;

            items.Add(new AdminBusinessReportDto(
                report.Id,
                report.BusinessId,
                business?.Name ?? "Unknown business",
                business?.Status.ToString() ?? "Unknown",
                report.UserId,
                reporter?.DisplayName ?? "Unknown user",
                report.ReportType.ToString(),
                report.Name,
                report.Email,
                report.Phone,
                report.Message,
                report.Status.ToString(),
                report.CreatedAt,
                report.ReviewedAt,
                report.RowVersion));
        }

        return new PagedResult<AdminBusinessReportDto>(items, query.Page, query.PageSize, total);
    }

    private static bool IsValidId(string? value) => !string.IsNullOrWhiteSpace(value) && ObjectId.TryParse(value, out _);
}
