namespace Intercon.Domain.Enums;

public enum ReportTargetType
{
    Business = 0,
    Review = 1,
    Comment = 2,
    User = 3
}

public enum ReportReason
{
    Spam = 0,
    Offensive = 1,
    Fake = 2,
    Other = 3
}

public enum ReportStatus
{
    Open = 0,
    Resolved = 1,
    Dismissed = 2
}

public enum ReportResolution
{
    None = 0,
    ContentDeleted = 1,
    UserBanned = 2,
    Dismissed = 3,
    UserTimedOut = 4
}
