using FluentValidation;
using Microsoft.Extensions.Logging;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Common;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Domain.Enums;
using OpenDirectory.Domain.Exceptions;

namespace OpenDirectory.Application.Services;

/// <summary>Contact form used by signed-in users.</summary>
public sealed class SupportService(
    ISupportMessageRepository messages,
    INotificationRepository notifications,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IValidator<SubmitSupportRequest> validator,
    ILogger<SupportService> logger) : ISupportService
{
    public async Task<SupportMessageSubmittedDto> SubmitAsync(SubmitSupportRequest request, CancellationToken ct)
    {
        var userId = RequireUser();
        await validator.ValidateAndThrowAsync(request, ct);

        var user = await users.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException(ErrorCodes.UserNotFound, "User not found.");

        var message = new SupportMessage
        {
            UserId = userId,
            Title = request.Title.NullIfBlank(),
            Name = request.Name.Trim(),
            Phone = request.Phone.NullIfBlank(),
            Email = request.Email.NullIfBlank(),
            Message = request.Message.Trim()
        };
        messages.Add(message);
        notifications.Add(NotificationFactory.SupportReceived(user));
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("User {UserId} sent support message {MessageId}", userId, message.Id);
        return new SupportMessageSubmittedDto(message.Id, message.CreatedAt);
    }

    private string RequireUser() =>
        currentUser.UserId ?? throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
}

/// <summary>Admin inbox for support messages: list, open (reads the message) and reply.</summary>
public sealed class SupportAdminService(
    ISupportMessageRepository messages,
    INotificationRepository notifications,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IValidator<AdminReplySupportRequest> replyValidator,
    ILogger<SupportAdminService> logger) : ISupportAdminService
{
    public async Task<PagedResult<SupportMessageSummaryDto>> GetMessagesAsync(AdminSupportListRequest request, CancellationToken ct)
    {
        RequireAdmin();
        var (page, size) = Paging.Normalize(request.Page, request.PageSize);
        var result = await messages.SearchAsync(request.Search.NullIfBlank(), request.Status, page, size, ct);
        return new PagedResult<SupportMessageSummaryDto>(
            result.Items.Select(m => m.ToSummaryDto()).ToList(), result.Page, result.PageSize, result.TotalCount);
    }

    public async Task<SupportMessageDetailDto> OpenMessageAsync(string id, CancellationToken ct)
    {
        RequireAdmin();
        var message = await LoadAsync(id, ct);

        // Opening the message is what marks it as read; replied messages keep their status.
        if (message.Status == SupportMessageStatus.Unread)
        {
            message.Status = SupportMessageStatus.Read;
            message.ReadAt = clock.UtcNow;
            await unitOfWork.SaveChangesAsync(ct);
        }

        return message.ToDetailDto(await messages.GetRepliesAsync(id, ct));
    }

    public async Task<SupportMessageDetailDto> ReplyAsync(string id, AdminReplySupportRequest request, CancellationToken ct)
    {
        var adminId = RequireAdmin();
        await replyValidator.ValidateAndThrowAsync(request, ct);

        var message = await LoadAsync(id, ct);
        var user = await users.GetByIdAsync(message.UserId, ct)
            ?? throw new NotFoundException(ErrorCodes.UserNotFound, "User not found.");

        var text = request.Message.Trim();
        messages.AddReply(new SupportReply { SupportMessageId = message.Id, AdminUserId = adminId, Message = text });
        message.Status = SupportMessageStatus.Replied;
        message.ReadAt ??= clock.UtcNow;
        notifications.Add(NotificationFactory.SupportReplied(user, text));

        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Admin {AdminId} replied to support message {MessageId}", adminId, id);

        return message.ToDetailDto(await messages.GetRepliesAsync(id, ct));
    }

    private async Task<SupportMessage> LoadAsync(string id, CancellationToken ct) =>
        await messages.GetByIdAsync(id, ct) ?? throw new NotFoundException(ErrorCodes.SupportMessageNotFound, "Support message not found.");

    private string RequireAdmin()
    {
        if (currentUser.UserId is not { } id)
            throw new UnauthorizedAppException(ErrorCodes.InvalidCredentials, "Authentication required.");
        if (!currentUser.IsAdmin)
            throw new ForbiddenException(ErrorCodes.AdminRequired, "Administrator access is required.");
        return id;
    }
}
