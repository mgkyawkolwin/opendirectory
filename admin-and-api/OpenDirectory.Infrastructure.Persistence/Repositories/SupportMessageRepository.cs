using Microsoft.EntityFrameworkCore;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Infrastructure.Persistence.Repositories;

internal sealed class SupportMessageRepository(AppDbContext db) : ISupportMessageRepository
{
    public void Add(SupportMessage message) => db.SupportMessages.Add(message);

    public void AddReply(SupportReply reply) => db.SupportReplies.Add(reply);

    public Task<SupportMessage?> GetByIdAsync(string id, CancellationToken ct) =>
        !IdGuard.IsValid(id)
            ? Task.FromResult<SupportMessage?>(null)
            : db.SupportMessages.Include(m => m.User).FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IReadOnlyList<SupportReply>> GetRepliesAsync(string messageId, CancellationToken ct) =>
        !IdGuard.IsValid(messageId)
            ? []
            : await db.SupportReplies.AsNoTracking()
                .Where(r => r.SupportMessageId == messageId)
                .OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
                .ToListAsync(ct);

    public async Task<PagedResult<SupportMessage>> SearchAsync(string? search, SupportMessageStatus? status, int page, int pageSize, CancellationToken ct)
    {
        IQueryable<SupportMessage> query = db.SupportMessages.AsNoTracking().Include(m => m.User);

        if (status is { } s)
            query = query.Where(m => m.Status == s);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(m => m.Name.Contains(term)
                || (m.Title != null && m.Title.Contains(term))
                || (m.Email != null && m.Email.Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(m => m.CreatedAt).ThenBy(m => m.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        return new PagedResult<SupportMessage>(rows, page, pageSize, total);
    }
}
