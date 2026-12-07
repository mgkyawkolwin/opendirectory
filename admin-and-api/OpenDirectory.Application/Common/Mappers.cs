using OpenDirectory.Application.Abstractions;
using OpenDirectory.Domain.Entities;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Application.Common;

internal static class Mappers
{
    public static UserDto ToDto(this User u, IObjectStorageUrlSigner? signer = null) =>
        new(u.Id, u.Email, u.DisplayName, signer?.SignReadUrl(u.AvatarUrl) ?? u.AvatarUrl, u.Role.ToString(), u.PreferredLanguage,
            u.IsActive, u.RowVersion, u.Username, u.Phone, u.Address, u.VerificationStatus.ToString(), u.VerificationNote, u.State, u.City, u.CountryCode);

    public static AdminUserDto ToAdminDto(this User u, IObjectStorageUrlSigner? signer = null) =>
        new(u.Id, u.Email, u.DisplayName, signer?.SignReadUrl(u.AvatarUrl) ?? u.AvatarUrl, u.Role.ToString(), u.PreferredLanguage, u.IsActive,
            u.CreatedAt, u.LastLoginAt, u.RowVersion, u.Username, u.Phone, u.Address, u.VerificationStatus.ToString(), u.VerificationNote,
            signer?.SignReadUrl(u.IdFrontImageUrl) ?? u.IdFrontImageUrl, signer?.SignReadUrl(u.IdBackImageUrl) ?? u.IdBackImageUrl,
            u.State, u.City, u.CountryCode, u.UpdatedAt);

    public static NotificationDto ToDto(this Notification n, string? language)
    {
        var (title, message) = NotificationTexts.Render(n, language);
        return new(n.Id, n.Type.ToString(), title, message, n.Reason, n.IsRead, n.CreatedAt);
    }

    public static SupportMessageSummaryDto ToSummaryDto(this SupportMessage m) =>
        new(m.Id, m.UserId, m.User?.DisplayName ?? string.Empty, m.Title, m.Name, m.Email, m.Status.ToString(), m.CreatedAt, m.ReadAt);

    public static SupportMessageDetailDto ToDetailDto(this SupportMessage m, IEnumerable<SupportReply> replies) =>
        new(m.Id, m.UserId, m.User?.DisplayName ?? string.Empty, m.User?.Email ?? string.Empty, m.Title, m.Name, m.Phone, m.Email,
            m.Message, m.Status.ToString(), m.CreatedAt, m.ReadAt,
            replies.Select(r => new SupportReplyDto(r.Id, r.Message, r.CreatedAt)).ToList());

    public static string? NormalizeCountryCode(this string? value) => value.NullIfBlank()?.ToUpperInvariant();

    public static string? NullIfBlank(this string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static void Apply(this Business b, BusinessInput input)
    {
        b.Name = input.Name.Trim();
        b.LocalName = input.LocalName.NullIfBlank();
        b.CategoryId = input.CategoryId;
        b.Description = input.Description.NullIfBlank();
        b.Phone = input.Phone.NullIfBlank();
        b.ViberUrl = input.ViberUrl.NullIfBlank();
        b.TelegramUrl = input.TelegramUrl.NullIfBlank();
        b.WhatsAppUrl = input.WhatsAppUrl.NullIfBlank();
        b.LineUrl = input.LineUrl.NullIfBlank();
        b.Email = input.Email.NullIfBlank();
        b.Website = input.Website.NullIfBlank();
        b.FacebookUrl = input.FacebookUrl.NullIfBlank();
        b.InstagramUrl = input.InstagramUrl.NullIfBlank();
        b.TiktokUrl = input.TiktokUrl.NullIfBlank();
        b.YoutubeUrl = input.YoutubeUrl.NullIfBlank();
        b.Address = input.Address.NullIfBlank();
        b.City = input.City.NullIfBlank();
        b.State = input.State.NullIfBlank();
        b.CountryCode = input.CountryCode.Trim().ToUpperInvariant();
        b.MapLocationUrl = input.MapLocationUrl.NullIfBlank();
        b.BannerImageUrl = input.BannerImageUrl.NullIfBlank();
        b.LogoImageUrl = input.LogoImageUrl.NullIfBlank();
        b.GalleryImageUrls = input.GalleryImageUrls?
            .Select(url => url.NullIfBlank())
            .Where(url => url is not null)
            .Select(url => url!)
            .Distinct(StringComparer.Ordinal)
            .Take(30)
            .ToList() ?? [];
    }
}
