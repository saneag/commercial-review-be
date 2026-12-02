using Intercon.Application.Abstractions;
using Intercon.Domain.Entities;
using Intercon.Domain.Pagination;
using Intercon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Intercon.Infrastructure.Repositories;

public class NotificationRepository(InterconDbContext context) : INotificationRepository
{
    public async Task<PaginatedList<Notification>> GetPaginatedByUserAsync(
        int userId,
        NotificationParameters parameters,
        CancellationToken cancellationToken)
    {
        var notifications = context.Notifications
            .AsNoTracking()
            .Include(x => x.Actor)
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedDate);

        return await PaginatedList<Notification>
            .ToPagedList(notifications, parameters.PageNumber, parameters.PageSize);
    }

    public async Task<int> GetUnreadCountAsync(int userId, CancellationToken cancellationToken)
    {
        return await context.Notifications
            .CountAsync(x => x.UserId == userId && !x.IsRead, cancellationToken);
    }

    public async Task MarkAsReadAsync(int userId, int notificationId, CancellationToken cancellationToken)
    {
        await context.Notifications
            .Where(x => x.UserId == userId && x.Id == notificationId)
            .ExecuteUpdateAsync(x => x.SetProperty(n => n.IsRead, true), cancellationToken);
    }

    public async Task MarkAllAsReadAsync(int userId, CancellationToken cancellationToken)
    {
        await context.Notifications
            .Where(x => x.UserId == userId && !x.IsRead)
            .ExecuteUpdateAsync(x => x.SetProperty(n => n.IsRead, true), cancellationToken);
    }
}
