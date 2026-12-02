using Intercon.Domain.Entities;
using Intercon.Domain.Pagination;

namespace Intercon.Application.Abstractions;

public interface INotificationRepository
{
    Task<PaginatedList<Notification>> GetPaginatedByUserAsync(int userId, NotificationParameters parameters, CancellationToken cancellationToken);
    Task<int> GetUnreadCountAsync(int userId, CancellationToken cancellationToken);
    Task MarkAsReadAsync(int userId, int notificationId, CancellationToken cancellationToken);
    Task MarkAllAsReadAsync(int userId, CancellationToken cancellationToken);
}
