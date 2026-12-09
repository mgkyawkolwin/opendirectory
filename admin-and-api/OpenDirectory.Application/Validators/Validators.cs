using FluentValidation;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Contracts.Admin;
using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Application.Validators;

internal static class Rules
{
    public static IRuleBuilderOptions<T, string> Password<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MinimumLength(8).MaximumLength(100)
            .Matches("[A-Za-z]").WithMessage("Password must contain a letter.")
            .Matches("[0-9]").WithMessage("Password must contain a digit.");

    public static IRuleBuilderOptions<T, string> Language<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(l => l is "en" or "my").WithMessage("Language must be 'en' or 'my'.");

    public static IRuleBuilderOptions<T, string> Username<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MinimumLength(3).MaximumLength(30)
            .Matches("^[A-Za-z0-9._-]+$").WithMessage("User name can only contain letters, digits, '.', '_' and '-'.");
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Username).Username();
        RuleFor(x => x.Password).Password();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.State).MaximumLength(100);
        RuleFor(x => x.City).MaximumLength(100);
        RuleFor(x => x.CountryCode).Length(2).When(x => !string.IsNullOrWhiteSpace(x.CountryCode));
        RuleFor(x => x.AvatarUrl).MaximumLength(500);
        RuleFor(x => x.PreferredLanguage!).Language().When(x => x.PreferredLanguage is not null);
    }
}

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Username).MaximumLength(256);
        RuleFor(x => x.Email).MaximumLength(256);
        RuleFor(x => x.Email).NotEmpty().WithMessage("User name is required.")
            .When(x => string.IsNullOrWhiteSpace(x.Username));
        RuleFor(x => x.Password).NotEmpty().MaximumLength(100);
    }
}

public sealed class SocialLoginRequestValidator : AbstractValidator<SocialLoginRequest>
{
    public SocialLoginRequestValidator()
    {
        RuleFor(x => x.Provider).NotEmpty().Must(p => Enum.TryParse<Domain.Enums.ExternalProvider>(p, true, out _))
            .WithMessage("Unsupported provider.");
        RuleFor(x => x.Token).NotEmpty().MaximumLength(4096);
        RuleFor(x => x.PreferredLanguage!).Language().When(x => x.PreferredLanguage is not null);
    }
}

public sealed class RefreshRequestValidator : AbstractValidator<RefreshRequest>
{
    public RefreshRequestValidator() => RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
}

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.AvatarUrl).MaximumLength(500);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.State).MaximumLength(100);
        RuleFor(x => x.City).MaximumLength(100);
        RuleFor(x => x.CountryCode).Length(2).When(x => !string.IsNullOrWhiteSpace(x.CountryCode));
        RuleFor(x => x.PreferredLanguage).Language();
    }
}

public sealed class SubmitVerificationRequestValidator : AbstractValidator<SubmitVerificationRequest>
{
    public SubmitVerificationRequestValidator()
    {
        RuleFor(x => x.IdFrontImageUrl).NotEmpty().MaximumLength(500);
        RuleFor(x => x.IdBackImageUrl).NotEmpty().MaximumLength(500);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Phone).MaximumLength(50);
    }
}

public sealed class UpdateClaimRequestValidator : AbstractValidator<UpdateClaimRequest>
{
    public UpdateClaimRequestValidator()
    {
        RuleFor(x => x.Notes).MaximumLength(4000);
        RuleFor(x => x.LegalName).MaximumLength(200);
        RuleFor(x => x.ContactPhone).MaximumLength(50);
        RuleFor(x => x.ContactEmail).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.ContactEmail));
        RuleFor(x => x.DocumentUrls)            .Must(urls => urls is null || urls.Count <= 10).WithMessage("A claim can contain up to 10 documents.");
        RuleForEach(x => x.DocumentUrls).MaximumLength(500);
        RuleFor(x => x.RowVersion).GreaterThan(0);
    }
}

internal static class SocialUrlRules
{
    public static IRuleBuilderOptions<T, string?> SocialUrl<T>(this IRuleBuilder<T, string?> rule, string network) =>
        rule.MaximumLength(500)
            .Must(u => string.IsNullOrWhiteSpace(u)
                || (Uri.TryCreate(u, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https")))
            .WithMessage($"{network} link must be a valid http(s) URL.");
}

public abstract class BusinessInputValidator<T> : AbstractValidator<T> where T : BusinessInput
{
    protected BusinessInputValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.LocalName).MaximumLength(200);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Description).MaximumLength(4000);
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Website).MaximumLength(500)
            .Must(u => Uri.TryCreate(u, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https"))
            .WithMessage("Website must be a valid http(s) URL.")
            .When(x => !string.IsNullOrWhiteSpace(x.Website));
        RuleFor(x => x.FacebookUrl).SocialUrl("Facebook");
        RuleFor(x => x.InstagramUrl).SocialUrl("Instagram");
        RuleFor(x => x.TiktokUrl).SocialUrl("TikTok");
        RuleFor(x => x.YoutubeUrl).SocialUrl("YouTube");
        RuleFor(x => x.ViberUrl).SocialUrl("Viber");
        RuleFor(x => x.TelegramUrl).SocialUrl("Telegram");
        RuleFor(x => x.WhatsAppUrl).SocialUrl("WhatsApp");
        RuleFor(x => x.LineUrl).SocialUrl("LINE");
        RuleFor(x => x.BannerImageUrl).MaximumLength(500);
        RuleFor(x => x.LogoImageUrl).MaximumLength(500);
        RuleFor(x => x.GalleryImageUrls)
            .Must(urls => urls is null || urls.Count <= 30)
            .WithMessage("Gallery can contain up to 30 images.");
        RuleForEach(x => x.GalleryImageUrls).MaximumLength(500);
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.City).MaximumLength(100);
        RuleFor(x => x.State).MaximumLength(100);
        RuleFor(x => x.CountryCode).NotEmpty().Length(2);
        RuleFor(x => x.MapLocationUrl).MaximumLength(500)
            .Must(u => string.IsNullOrWhiteSpace(u)
                || (Uri.TryCreate(u, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https")))
            .WithMessage("Map location link must be a valid http(s) URL.");
    }
}

public sealed class CreateBusinessRequestValidator : BusinessInputValidator<CreateBusinessRequest>;

public sealed class UpdateBusinessRequestValidator : BusinessInputValidator<UpdateBusinessRequest>
{
    public UpdateBusinessRequestValidator() => RuleFor(x => x.RowVersion).GreaterThan(0);
}

public sealed class RateBusinessRequestValidator : AbstractValidator<RateBusinessRequest>
{
    public RateBusinessRequestValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(1, 5);
        RuleFor(x => x.Comment).MaximumLength(2000);
    }
}

public sealed class UpdateBusinessStatusRequestValidator : AbstractValidator<UpdateBusinessStatusRequest>
{
    public UpdateBusinessStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.RowVersion).GreaterThan(0);
    }
}

public sealed class AdminUpdateUserRequestValidator : AbstractValidator<AdminUpdateUserRequest>
{
    public AdminUpdateUserRequestValidator()
    {
        RuleFor(x => x.RowVersion).GreaterThan(0);
        RuleFor(x => x.Role).IsInEnum().When(x => x.Role.HasValue);
        RuleFor(x => x.DisplayName!).NotEmpty().MaximumLength(100).When(x => x.DisplayName is not null);
    }
}

public sealed class AdminCreateUserRequestValidator : AbstractValidator<AdminCreateUserRequest>
{
    public AdminCreateUserRequestValidator()
    {
        RuleFor(x => x.Username).Username();
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Password).Password();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Role).IsInEnum();
        RuleFor(x => x.PreferredLanguage).Language();
    }
}

public sealed class AdminReviewVerificationRequestValidator : AbstractValidator<AdminReviewVerificationRequest>
{
    public AdminReviewVerificationRequestValidator()
    {
        RuleFor(x => x.Status).Must(s => s is VerificationStatus.Verified or VerificationStatus.Rejected)
            .WithMessage("Status must be Verified or Rejected.");
        RuleFor(x => x.Note).MaximumLength(1000);
        RuleFor(x => x.RowVersion).GreaterThan(0);
    }
}

public sealed class AdminReviewClaimRequestValidator : AbstractValidator<AdminReviewClaimRequest>
{
    public AdminReviewClaimRequestValidator()
    {
        RuleFor(x => x.Status).Must(s => s is ClaimStatus.Approved or ClaimStatus.Rejected)
            .WithMessage("Status must be Approved or Rejected.");
        RuleFor(x => x.ReviewNote).MaximumLength(2000);
        RuleFor(x => x.RowVersion).GreaterThan(0);
    }
}

public sealed class AdminResetPasswordRequestValidator : AbstractValidator<AdminResetPasswordRequest>
{
    public AdminResetPasswordRequestValidator() => RuleFor(x => x.NewPassword).Password();
}

public sealed class AdminCategoryUpsertRequestValidator : AbstractValidator<AdminCategoryUpsertRequest>
{
    public AdminCategoryUpsertRequestValidator()
    {
        RuleFor(x => x.NameEn).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("English name is required.").MaximumLength(100);
        RuleFor(x => x.NameMy).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Burmese name is required.").MaximumLength(100);
        RuleFor(x => x.Icon).MaximumLength(50);
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 100000);
        RuleFor(x => x.RowVersion).GreaterThanOrEqualTo(0);
    }
}

public sealed class AdminCountryUpsertRequestValidator : AbstractValidator<AdminCountryUpsertRequest>
{
    public AdminCountryUpsertRequestValidator()
    {
        RuleFor(x => x.Code).Matches("^[A-Za-z]{2}$").WithMessage("Country code must be two letters, for example MM.");
        RuleFor(x => x.NameEn).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("English name is required.").MaximumLength(100);
        RuleFor(x => x.NameMy).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Burmese name is required.").MaximumLength(100);
        RuleFor(x => x.RowVersion).GreaterThanOrEqualTo(0);
    }
}

public sealed class SubmitSupportRequestValidator : AbstractValidator<SubmitSupportRequest>
{
    public SubmitSupportRequestValidator()
    {
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x.Name).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Enter your name.").MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Message).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Enter your message.").MaximumLength(2000);
    }
}

public sealed class AdminReplySupportRequestValidator : AbstractValidator<AdminReplySupportRequest>
{
    public AdminReplySupportRequestValidator()
    {
        RuleFor(x => x.Message).Must(v => !string.IsNullOrWhiteSpace(v)).WithMessage("Reply cannot be empty.").MaximumLength(1000);
    }
}

public sealed class SubmitBusinessReportRequestValidator : AbstractValidator<SubmitBusinessReportRequest>
{
    public SubmitBusinessReportRequestValidator()
    {
        RuleFor(x => x.ReportType).IsInEnum();
        RuleFor(x => x.Name).MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.Email).MaximumLength(256).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Message).MaximumLength(2000);
    }
}
