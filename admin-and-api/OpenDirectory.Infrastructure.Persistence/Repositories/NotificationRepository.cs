using Microsoft.EntityFrameworkCore;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Domain.Entities;

namespace OpenDirectory.Infrastructure.Persistence.Repositories;

internal sealed class NotificationRepository(AppDbContext db) : INotificationRepository
{
    public void Add(Notification notification) => db.Notifications.Add(notification);

    public Task<Notification?> GetByIdAsync(string id, string userId, CancellationToken ct) =>
        !IdGuard.IsValid(id) || !IdGuard.IsValid(userId)
            ? Task.FromResult<Notification?>(null)
            : db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, ct);

    public async Task<IReadOnlyList<Notification>> GetUnreadAsync(string userId, CancellationToken ct) =>
        !IdGuard.IsValid(userId)
            ? []
            : await db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync(ct);

    public Task<int> CountUnreadAsync(string userId, CancellationToken ct) =>
        !IdGuard.IsValid(userId)
            ? Task.FromResult(0)
            : db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);

    public async Task<PagedResult<NotificationDto>> SearchAsync(string userId, int page, int pageSize, CancellationToken ct)
    {
        if (!IdGuard.IsValid(userId)) return new PagedResult<NotificationDto>([], page, pageSize, 0);

        var query = db.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(n => n.CreatedAt).ThenBy(n => n.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        var items = rows
            .Select(n => new NotificationDto(n.Id, n.Type.ToString(), n.Title, n.Message, n.Reason, n.IsRead, n.CreatedAt))
            .ToList();
        return new PagedResult<NotificationDto>(items, page, pageSize, total);
    }
}
