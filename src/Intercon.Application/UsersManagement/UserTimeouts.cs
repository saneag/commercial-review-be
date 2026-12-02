using Intercon.Application.DataTransferObjects.User;
using Intercon.Domain.Entities;

namespace Intercon.Application.UsersManagement;

public static class TimeoutDurations
{
    public const string InvalidMessage = "durationHours must be one of 1, 24, 168, 720 or null";

    public static readonly int[] AllowedHours = [1, 24, 168, 720];

    public static bool IsAllowed(int? hours) => hours is null || AllowedHours.Contains(hours.Value);
}

public static class UserTimeouts
{
    public static bool IsActive(bool isTimedOut, DateTime? until, DateTime now) =>
        isTimedOut && (until is null || until > now);

    public static TimeoutDto? ToDto(bool isTimedOut, DateTime? until, string? reason, DateTime now) =>
        IsActive(isTimedOut, until, now)
            ? new TimeoutDto(until is null ? null : DateTime.SpecifyKind(until.Value, DateTimeKind.Utc), reason ?? string.Empty)
            : null;

    public static TimeoutDto? ToDto(User user, DateTime now) =>
        ToDto(user.IsTimedOut, user.TimeoutUntil, user.TimeoutReason, now);

    public static string BlockedMessage(DateTime? until, string? reason) =>
        until is null
            ? $"Your account is in timeout. Reason: {reason}"
            : $"Your account is in timeout until {until.Value:yyyy-MM-dd HH:mm} UTC. Reason: {reason}";
}
