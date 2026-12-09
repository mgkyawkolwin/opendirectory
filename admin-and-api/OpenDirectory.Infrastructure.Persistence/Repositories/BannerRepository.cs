using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Domain.Entities;

namespace OpenDirectory.Infrastructure.Persistence.Repositories;

internal sealed class BannerRepository(AppDbContext db, IObjectStorageUrlSigner signer) : IBannerRepository
{
    public async Task<IReadOnlyList<BannerDto>> GetActiveAsync(CancellationToken ct)
    {
        var entries = await db.BannerEntries.AsNoTracking()
            .Where(b => b.IsActive)
            .ToListAsync(ct);

        return entries
            .OrderBy(b => b.SortOrder)
            .ThenByDescending(b => b.CreatedAt)
            .Select(b => new BannerDto(
                b.Id,
                b.Title,
                b.ImageObjectNames.Select(name => signer.SignReadUrl(name)).Where(url => url is not null).Cast<string>().ToList(),
                b.SortOrder))
            .Where(b => b.ImageUrls.Count > 0)
            .ToList();
    }

    public async Task<IReadOnlyList<AdminBannerDto>> GetAllAsync(CancellationToken ct)
    {
        var entries = await db.BannerEntries.AsNoTracking().ToListAsync(ct);
        return entries
            .OrderBy(b => b.SortOrder)
            .ThenByDescending(b => b.CreatedAt)
            .Select(b => new AdminBannerDto(
                b.Id,
                b.Title,
                b.ImageObjectNames.Select(name => signer.SignReadUrl(name)).Where(url => url is not null).Cast<string>().ToList(),
                b.IsActive,
                b.SortOrder,
                b.RowVersion,
                b.UpdatedAt))
            .ToList();
    }

    public Task<BannerEntry?> GetByIdAsync(string id, CancellationToken ct)
    {
        if (!ObjectId.TryParse(id, out _)) return Task.FromResult<BannerEntry?>(null);
        return db.BannerEntries.FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public void Add(BannerEntry entry) => db.BannerEntries.Add(entry);

    public void Remove(BannerEntry entry) => db.BannerEntries.Remove(entry);
}
