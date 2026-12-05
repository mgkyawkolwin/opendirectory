using OpenDirectory.Domain.Entities;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;

namespace OpenDirectory.Application.Common;

internal static class Mappers
{
    public static UserDto ToDto(this User u) =>
        new(u.Id, u.Email, u.DisplayName, u.AvatarUrl, u.Role.ToString(), u.PreferredLanguage, u.IsActive, u.RowVersion);

    public static AdminUserDto ToAdminDto(this User u) =>
        new(u.Id, u.Email, u.DisplayName, u.AvatarUrl, u.Role.ToString(), u.PreferredLanguage, u.IsActive,
            u.CreatedAt, u.LastLoginAt, u.RowVersion);

    public static string? NullIfBlank(this string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static void Apply(this Business b, BusinessInput input)
    {
        b.Name = input.Name.Trim();
        b.CategoryId = input.CategoryId;
        b.Description = input.Description.NullIfBlank();
        b.Phone = input.Phone.NullIfBlank();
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
