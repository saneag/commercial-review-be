using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects;
using Intercon.Domain.Pagination;

namespace Intercon.Application.NotificationsManagement;

public sealed record GetNotificationsQuery(int UserId, NotificationParameters Parameters)
    : IQuery<PaginatedResponse<NotificationDto>>;

internal sealed class GetNotificationsQueryHandler(INotificationRepository repository)
    : IQueryHandler<GetNotificationsQuery, PaginatedResponse<NotificationDto>>
{
    public async Task<PaginatedResponse<NotificationDto>> Handle(
        GetNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var notifications = await repository.GetPaginatedByUserAsync(
            request.UserId, request.Parameters, cancellationToken);

        return new PaginatedResponse<NotificationDto>
        {
            CurrentPage = notifications.CurrentPage,
            TotalPages = notifications.TotalPages,
            PageSize = notifications.PageSize,
            TotalCount = notifications.TotalCount,
            HasPrevious = notifications.HasPrevious,
            HasNext = notifications.HasNext,
            Items = notifications.Select(n => new NotificationDto(
                n.Id,
                n.Type,
                n.IsRead,
                n.CreatedDate,
                n.Actor is null ? null : $"{n.Actor.FirstName} {n.Actor.LastName}".Trim(),
                n.BusinessId,
                n.BusinessTitle,
                n.ReviewAuthorId,
                n.CommentId,
                n.Message)).ToList()
        };
    }
}

public sealed record GetUnreadNotificationsCountQuery(int UserId) : IQuery<int>;

internal sealed class GetUnreadNotificationsCountQueryHandler(INotificationRepository repository)
    : IQueryHandler<GetUnreadNotificationsCountQuery, int>
{
    public Task<int> Handle(GetUnreadNotificationsCountQuery request, CancellationToken cancellationToken)
        => repository.GetUnreadCountAsync(request.UserId, cancellationToken);
}

public sealed record MarkNotificationReadCommand(int UserId, int NotificationId) : ICommand;

internal sealed class MarkNotificationReadCommandHandler(INotificationRepository repository)
    : ICommandHandler<MarkNotificationReadCommand>
{
    public Task Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken)
        => repository.MarkAsReadAsync(request.UserId, request.NotificationId, cancellationToken);
}

public sealed record MarkAllNotificationsReadCommand(int UserId) : ICommand;

internal sealed class MarkAllNotificationsReadCommandHandler(INotificationRepository repository)
    : ICommandHandler<MarkAllNotificationsReadCommand>
{
    public Task Handle(MarkAllNotificationsReadCommand request, CancellationToken cancellationToken)
        => repository.MarkAllAsReadAsync(request.UserId, cancellationToken);
}
