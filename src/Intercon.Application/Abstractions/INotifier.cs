using Intercon.Domain.Enums;

namespace Intercon.Application.Abstractions;

public interface INotifier
{
    // Skips self-notifications; with dedupe a repeated (recipient, type, actor, target) is ignored.
    Task NotifyAsync(
        int userId,
        NotificationType type,
        int? actorId,
        int? businessId = null,
        string? businessTitle = null,
        int? reviewAuthorId = null,
        int? commentId = null,
        string? message = null,
        bool dedupe = false,
        CancellationToken cancellationToken = default);

    Task NotifyAdminsAsync(
        NotificationType type,
        int actorId,
        int? businessId,
        string? businessTitle,
        CancellationToken cancellationToken = default,
        string? message = null);
}
