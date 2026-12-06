namespace OpenDirectory.Domain.Exceptions;

/// <summary>Stable error codes returned to clients (the mobile app maps these to localized text).</summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
    public const string InternalError = "INTERNAL_ERROR";

    public const string EmailTaken = "EMAIL_TAKEN";
    public const string UsernameTaken = "USERNAME_TAKEN";
    public const string VerificationNotAllowed = "VERIFICATION_NOT_ALLOWED";
    public const string ClaimNotFound = "CLAIM_NOT_FOUND";
    public const string ClaimNotEditable = "CLAIM_NOT_EDITABLE";
    public const string NotificationNotFound = "NOTIFICATION_NOT_FOUND";
    public const string SupportMessageNotFound = "SUPPORT_MESSAGE_NOT_FOUND";
    public const string AlreadyOwner = "ALREADY_OWNER";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string InvalidRefreshToken = "INVALID_REFRESH_TOKEN";
    public const string UserDisabled = "USER_DISABLED";
    public const string UserNotFound = "USER_NOT_FOUND";
    public const string SocialTokenInvalid = "SOCIAL_TOKEN_INVALID";
    public const string SocialEmailRequired = "SOCIAL_EMAIL_REQUIRED";
    public const string SocialNotConfigured = "SOCIAL_NOT_CONFIGURED";

    public const string BusinessNotFound = "BUSINESS_NOT_FOUND";
    public const string CategoryNotFound = "CATEGORY_NOT_FOUND";
    public const string CountryNotFound = "COUNTRY_NOT_FOUND";
    public const string CategoryNameTaken = "CATEGORY_NAME_TAKEN";
    public const string CategoryInUse = "CATEGORY_IN_USE";
    public const string CountryCodeTaken = "COUNTRY_CODE_TAKEN";
    public const string CountryInUse = "COUNTRY_IN_USE";
    public const string CountryCodeLocked = "COUNTRY_CODE_LOCKED";
    public const string NotOwner = "NOT_OWNER";
    public const string AdminRequired = "ADMIN_REQUIRED";
    public const string BusinessNotApproved = "BUSINESS_NOT_APPROVED";
    public const string CannotRateOwnBusiness = "CANNOT_RATE_OWN_BUSINESS";
    public const string RatingNotFound = "RATING_NOT_FOUND";
    public const string CannotChangeOwnAccess = "CANNOT_CHANGE_OWN_ACCESS";
}
