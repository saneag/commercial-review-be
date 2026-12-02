namespace Intercon.Domain.Enums;

// Approved is 0 so existing rows and new admin-created businesses need no explicit value.
public enum BusinessStatus
{
    Approved = 0,
    Pending = 1
}
