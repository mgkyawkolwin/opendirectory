using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Application.Services;

/// <summary>The signed-in user's in-app messages.</summary>
public sealed class NotificationService(
    INotificationRepository notifications,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser) : INotificationService
{
    public Task<PagedResult<NotificationDto>> GetMineAsync(int page, int pageSize, CancellationToken ct)
    {
        var (p, size) = Paging.Normalize(page, pageSize);
        return notifications.SearchAsync(RequireUser(), p, size, ct);
    }

    public async Task<NotificationDto> GetAsync(string id, CancellationToken ct) =>
        (await LoadAsync(id, ct)).ToDto();

    public async Task<UnreadCountDto> GetUnreadCountAsync(CancellationToken ct) =>
        new(await notifications.CountUnreadAsync(RequireUser(), ct));

    public async Task<NotificationDto> MarkReadAsync(string id, CancellationToken ct)
    {
        var notification = await LoadAsync(id, ct);
        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await unitOfWork.SaveChangesAsync(ct);
        }

        return notification.ToDto();
    }

    public async Task MarkAllReadAsync(CancellationToken ct)
    {
        var unread = await notifications.GetUnreadAsync(RequireUser(), ct);
        if (unread.Count == 0) return;

        foreach (var notification in unread)
            notification.IsRead = true;
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<Domain.Entities.Notification> LoadAsync(string id, CancellationToken ct) =>
        await notifications.GetByIdAsync(id, RequireUser(), ct)
            ?? throw new NotFoundException(ErrorCodes.NotificationNotFound, "Notification not found.");

    private string RequireUser() =>
        currentUser.UserId ?? throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
}
