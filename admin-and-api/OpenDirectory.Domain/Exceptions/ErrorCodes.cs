namespace OpenDirectory.Domain.Exceptions;

/// <summary>Stable error codes returned to clients (the mobile app maps these to localized text).</summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
    public const string InternalError = "INTERNAL_ERROR";

    public const string EmailTaken = "EMAIL_TAKEN";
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
    public const string NotOwner = "NOT_OWNER";
    public const string AdminRequired = "ADMIN_REQUIRED";
    public const string BusinessNotApproved = "BUSINESS_NOT_APPROVED";
    public const string CannotRateOwnBusiness = "CANNOT_RATE_OWN_BUSINESS";
    public const string RatingNotFound = "RATING_NOT_FOUND";
    public const string CannotChangeOwnAccess = "CANNOT_CHANGE_OWN_ACCESS";
}
