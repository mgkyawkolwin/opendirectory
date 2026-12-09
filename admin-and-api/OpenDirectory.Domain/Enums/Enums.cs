namespace OpenDirectory.Domain.Enums;

public enum UserRole
{
    User,
    Admin
}

public enum BusinessStatus
{
    Pending,
    Approved,
    Rejected,
    Disabled
}

public enum ExternalProvider
{
    Google,
    Facebook
}

public enum VerificationStatus
{
    Unverified,
    Pending,
    Verified,
    Rejected
}

public enum NotificationType
{
    VerificationSubmitted,
    VerificationApproved,
    VerificationRejected,
    BusinessRated,
    BusinessLiked,
    BusinessFavorited,
    ClaimSubmitted,
    ClaimReceived,
    ClaimApproved,
    ClaimRejected,
    BusinessApproved,
    BusinessRejected,
    BusinessDisabled,
    SupportReceived,
    SupportReplied
}

public enum ClaimStatus
{
    Pending,
    Approved,
    Rejected
}

/// <summary>Lifecycle of a message sent through the in-app contact form.</summary>
public enum SupportMessageStatus
{
    Unread,
    Read,
    Replied
}

/// <summary>Review status for a reported rating/comment.</summary>
public enum RatingReportStatus
{
    Pending,
    Resolved,
    Unrelevant,
    Duplicate
}

public enum BusinessReportType
{
    FraudScamFake,
    Duplicate
}

public enum BusinessReportStatus
{
    Pending,
    Reviewed
}
