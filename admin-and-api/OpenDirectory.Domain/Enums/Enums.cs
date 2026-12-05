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
    VerificationApproved,
    VerificationRejected
}

public enum ClaimStatus
{
    Pending,
    Approved,
    Rejected
}
