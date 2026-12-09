using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpenDirectory.Domain.Common;
using OpenDirectory.Domain.Entities;
using System.Text.Json;

namespace OpenDirectory.Infrastructure.Persistence.Configurations;

internal abstract class BaseConfiguration<T> : IEntityTypeConfiguration<T> where T : BaseEntity
{
    public void Configure(EntityTypeBuilder<T> b)
    {
        b.HasKey(e => e.Id);
        b.Property(e => e.RowVersion).IsConcurrencyToken();
        ConfigureEntity(b);
    }

    protected abstract void ConfigureEntity(EntityTypeBuilder<T> b);
}

internal sealed class UserConfiguration() : BaseConfiguration<User>
{
    protected override void ConfigureEntity(EntityTypeBuilder<User> b)
    {
        b.Property(e => e.Username).HasMaxLength(50);
        b.HasIndex(e => e.Username).IsUnique();
        // Email is optional (stored as an empty string), so uniqueness is enforced by the service layer instead.
        b.Property(e => e.Email).HasMaxLength(256).IsRequired();
        b.HasIndex(e => e.Email);
        b.Property(e => e.PasswordHash).HasMaxLength(256);
        b.Property(e => e.DisplayName).HasMaxLength(100).IsRequired();
        b.Property(e => e.Phone).HasMaxLength(50);
        b.Property(e => e.Address).HasMaxLength(500);
        b.Property(e => e.State).HasMaxLength(100);
        b.Property(e => e.City).HasMaxLength(100);
        b.Property(e => e.CountryCode).HasMaxLength(2);
        b.Property(e => e.AvatarUrl).HasMaxLength(500);
        b.Property(e => e.VerificationStatus).HasMaxLength(20);
        b.Property(e => e.IdFrontImageUrl).HasMaxLength(500);
        b.Property(e => e.IdBackImageUrl).HasMaxLength(500);
        b.Property(e => e.VerificationNote).HasMaxLength(1000);
        b.Property(e => e.Role).HasMaxLength(20);
        b.Property(e => e.PreferredLanguage).HasMaxLength(5);
        b.Property(e => e.LastLoginAt).HasPrecision(6);
    }
}

internal sealed class UserExternalLoginConfiguration() : BaseConfiguration<UserExternalLogin>
{
    protected override void ConfigureEntity(EntityTypeBuilder<UserExternalLogin> b)
    {
        b.Property(e => e.Provider).HasMaxLength(20);
        b.Property(e => e.ProviderKey).HasMaxLength(200).IsRequired();
        b.HasIndex(e => new { e.Provider, e.ProviderKey }).IsUnique();
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RefreshTokenConfiguration() : BaseConfiguration<RefreshToken>
{
    protected override void ConfigureEntity(EntityTypeBuilder<RefreshToken> b)
    {
        b.Property(e => e.TokenHash).HasMaxLength(128).IsRequired();
        b.HasIndex(e => e.TokenHash).IsUnique();
        b.Property(e => e.DeviceId).HasMaxLength(100);
        b.Property(e => e.ExpiresAt).HasPrecision(6);
        b.Property(e => e.RevokedAt).HasPrecision(6);
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CategoryConfiguration() : BaseConfiguration<Category>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Category> b)
    {
        b.Property(e => e.NameEn).HasMaxLength(100).IsRequired();
        b.Property(e => e.NameMy).HasMaxLength(100).IsRequired();
        b.Property(e => e.Icon).HasMaxLength(50);
        b.HasIndex(e => e.NameEn).IsUnique();
    }
}

internal sealed class CountryConfiguration() : BaseConfiguration<Country>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Country> b)
    {
        b.Property(e => e.Code).HasMaxLength(2).IsRequired();
        b.Property(e => e.NameEn).HasMaxLength(100).IsRequired();
        b.Property(e => e.NameMy).HasMaxLength(100).IsRequired();
        b.HasIndex(e => e.Code).IsUnique();
    }
}

internal sealed class BusinessConfiguration() : BaseConfiguration<Business>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override void ConfigureEntity(EntityTypeBuilder<Business> b)
    {
        b.Property(e => e.Name).HasMaxLength(200).IsRequired();
        b.Property(e => e.LocalName).HasMaxLength(200);
        b.Property(e => e.Phone).HasMaxLength(50);
        b.Property(e => e.Email).HasMaxLength(256);
        b.Property(e => e.Website).HasMaxLength(500);
        b.Property(e => e.FacebookUrl).HasMaxLength(500);
        b.Property(e => e.InstagramUrl).HasMaxLength(500);
        b.Property(e => e.TiktokUrl).HasMaxLength(500);
        b.Property(e => e.YoutubeUrl).HasMaxLength(500);
        b.Property(e => e.ViberUrl).HasMaxLength(500);
        b.Property(e => e.TelegramUrl).HasMaxLength(500);
        b.Property(e => e.WhatsAppUrl).HasMaxLength(500);
        b.Property(e => e.LineUrl).HasMaxLength(500);
        b.Property(e => e.Address).HasMaxLength(500);
        b.Property(e => e.City).HasMaxLength(100);
        b.Property(e => e.State).HasMaxLength(100);
        b.Property(e => e.CountryCode).HasMaxLength(2).IsRequired();
        b.Property(e => e.BannerImageUrl).HasMaxLength(500);
        b.Property(e => e.LogoImageUrl).HasMaxLength(500);
        b.Property(e => e.GalleryImageUrls)
            .HasConversion(
                value => JsonSerializer.Serialize(value, JsonOptions),
                value => string.IsNullOrWhiteSpace(value)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(value, JsonOptions) ?? new List<string>())
            .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                (left, right) => left!.SequenceEqual(right!),
                value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode(StringComparison.Ordinal))),
                value => value.ToList()));
        b.Property(e => e.Status).HasMaxLength(20);
        b.HasIndex(e => new { e.Status, e.CreatedAt });
        b.HasIndex(e => e.OwnerUserId);
        b.HasOne(e => e.Owner).WithMany().HasForeignKey(e => e.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(e => e.Category).WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class BusinessClaimConfiguration() : BaseConfiguration<BusinessClaim>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override void ConfigureEntity(EntityTypeBuilder<BusinessClaim> b)
    {
        b.Property(e => e.Status).HasMaxLength(20);
        b.Property(e => e.Notes).HasMaxLength(4000);
        b.Property(e => e.LegalName).HasMaxLength(200);
        b.Property(e => e.ContactPhone).HasMaxLength(50);
        b.Property(e => e.ContactEmail).HasMaxLength(256);
        b.Property(e => e.ReviewNote).HasMaxLength(2000);
        b.Property(e => e.ReviewedAt).HasPrecision(6);
        b.Property(e => e.DocumentUrls)
            .HasConversion(
                value => JsonSerializer.Serialize(value, JsonOptions),
                value => string.IsNullOrWhiteSpace(value)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(value, JsonOptions) ?? new List<string>())
            .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                (left, right) => left!.SequenceEqual(right!),
                value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode(StringComparison.Ordinal))),
                value => value.ToList()));
        b.HasIndex(e => new { e.BusinessId, e.UserId });
        b.HasIndex(e => new { e.Status, e.CreatedAt });
        b.HasOne(e => e.Business).WithMany().HasForeignKey(e => e.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class NotificationConfiguration() : BaseConfiguration<Notification>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Notification> b)
    {
        b.Property(e => e.Type).HasMaxLength(40);
        b.Property(e => e.Title).HasMaxLength(200).IsRequired();
        b.Property(e => e.Message).HasMaxLength(2000).IsRequired();
        b.Property(e => e.ActorName).HasMaxLength(200);
        b.Property(e => e.SubjectName).HasMaxLength(200);
        b.Property(e => e.Reason).HasMaxLength(1000);
        b.HasIndex(e => new { e.UserId, e.CreatedAt });
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SupportMessageConfiguration() : BaseConfiguration<SupportMessage>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SupportMessage> b)
    {
        b.Property(e => e.Title).HasMaxLength(200);
        b.Property(e => e.Name).HasMaxLength(100).IsRequired();
        b.Property(e => e.Phone).HasMaxLength(50);
        b.Property(e => e.Email).HasMaxLength(256);
        b.Property(e => e.Message).HasMaxLength(2000).IsRequired();
        b.Property(e => e.Status).HasMaxLength(20);
        b.Property(e => e.ReadAt).HasPrecision(6);
        b.HasIndex(e => new { e.Status, e.CreatedAt });
        b.HasIndex(e => new { e.UserId, e.CreatedAt });
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SupportReplyConfiguration() : BaseConfiguration<SupportReply>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SupportReply> b)
    {
        b.Property(e => e.Message).HasMaxLength(2000).IsRequired();
        b.HasIndex(e => new { e.SupportMessageId, e.CreatedAt });
        b.HasOne(e => e.SupportMessage).WithMany().HasForeignKey(e => e.SupportMessageId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BusinessLikeConfiguration() : BaseConfiguration<BusinessLike>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BusinessLike> b)
    {
        b.HasIndex(e => new { e.BusinessId, e.UserId }).IsUnique();
        b.HasOne(e => e.Business).WithMany().HasForeignKey(e => e.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BusinessFavoriteConfiguration() : BaseConfiguration<BusinessFavorite>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BusinessFavorite> b)
    {
        b.HasIndex(e => new { e.BusinessId, e.UserId }).IsUnique();
        b.HasOne(e => e.Business).WithMany().HasForeignKey(e => e.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BusinessRatingConfiguration() : BaseConfiguration<BusinessRating>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BusinessRating> b)
    {
        b.Property(e => e.Comment).HasMaxLength(2000);
        b.HasIndex(e => new { e.BusinessId, e.UserId }).IsUnique();
        b.HasOne(e => e.Business).WithMany().HasForeignKey(e => e.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PageActivityLogConfiguration() : BaseConfiguration<PageActivityLog>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PageActivityLog> b)
    {
        b.Property(e => e.PageName).HasMaxLength(100).IsRequired();
        b.Property(e => e.HttpMethod).HasMaxLength(10).IsRequired();
        b.Property(e => e.Path).HasMaxLength(500).IsRequired();
        b.Property(e => e.QueryString).HasMaxLength(1000);
        b.Property(e => e.DeviceId).HasMaxLength(100);
        b.Property(e => e.Platform).HasMaxLength(30);
        b.Property(e => e.AppLanguage).HasMaxLength(10);
        b.Property(e => e.IpAddress).HasMaxLength(45);
        b.Property(e => e.UserAgent).HasMaxLength(500);
        b.HasIndex(e => new { e.PageName, e.AccessedAt });
    }
}

internal sealed class RatingReportConfiguration() : BaseConfiguration<RatingReport>
{
    protected override void ConfigureEntity(EntityTypeBuilder<RatingReport> b)
    {
        b.Property(e => e.Status).HasMaxLength(20);
        b.Property(e => e.Reason).HasMaxLength(2000);
        b.Property(e => e.ReviewedAt).HasPrecision(6);
        b.HasIndex(e => new { e.RatingId, e.ReporterUserId }).IsUnique();
        b.HasIndex(e => new { e.Status, e.CreatedAt });
        b.HasOne(e => e.Rating).WithMany().HasForeignKey(e => e.RatingId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(e => e.Reporter).WithMany().HasForeignKey(e => e.ReporterUserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BusinessReportConfiguration() : BaseConfiguration<BusinessReport>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BusinessReport> b)
    {
        b.Property(e => e.ReportType).HasMaxLength(30);
        b.Property(e => e.Status).HasMaxLength(20);
        b.Property(e => e.Name).HasMaxLength(100);
        b.Property(e => e.Email).HasMaxLength(256);
        b.Property(e => e.Phone).HasMaxLength(50);
        b.Property(e => e.Message).HasMaxLength(2000);
        b.Property(e => e.ReviewedAt).HasPrecision(6);
        b.HasIndex(e => new { e.BusinessId, e.CreatedAt });
        b.HasIndex(e => new { e.UserId, e.CreatedAt });
        b.HasIndex(e => new { e.Status, e.CreatedAt });
        b.HasOne(e => e.Business).WithMany().HasForeignKey(e => e.BusinessId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class BannerEntryConfiguration() : BaseConfiguration<BannerEntry>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override void ConfigureEntity(EntityTypeBuilder<BannerEntry> b)
    {
        b.Property(e => e.Title).HasMaxLength(200);
        b.Property(e => e.ImageObjectNames)
            .HasConversion(
                value => JsonSerializer.Serialize(value, JsonOptions),
                value => string.IsNullOrWhiteSpace(value)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(value, JsonOptions) ?? new List<string>())
            .Metadata.SetValueComparer(new ValueComparer<List<string>>(
                (left, right) => left!.SequenceEqual(right!),
                value => value.Aggregate(0, (hash, item) => HashCode.Combine(hash, item.GetHashCode(StringComparison.Ordinal))),
                value => value.ToList()));
        b.HasIndex(e => new { e.IsActive, e.SortOrder, e.CreatedAt });
    }
}
