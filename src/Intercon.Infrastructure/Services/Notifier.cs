using Intercon.Application.Abstractions;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Intercon.Infrastructure.Services;

public class Notifier(InterconDbContext context) : INotifier
{
    public async Task NotifyAsync(
        int userId,
        NotificationType type,
        int? actorId,
        int? businessId = null,
        string? businessTitle = null,
        int? reviewAuthorId = null,
        int? commentId = null,
        string? message = null,
        bool dedupe = false,
        CancellationToken cancellationToken = default)
    {
        if (actorId == userId) return;

        if (dedupe && await context.Notifications.AnyAsync(
                n => n.UserId == userId
                     && n.Type == type
                     && n.ActorId == actorId
                     && n.BusinessId == businessId
                     && n.ReviewAuthorId == reviewAuthorId
                     && n.CommentId == commentId,
                cancellationToken))
        {
            return;
        }

        await context.Notifications.AddAsync(new Notification
        {
            UserId = userId,
            Type = type,
            ActorId = actorId,
            BusinessId = businessId,
            BusinessTitle = businessTitle,
            ReviewAuthorId = reviewAuthorId,
            CommentId = commentId,
            Message = message,
        }, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task NotifyAdminsAsync(
        NotificationType type,
        int actorId,
        int? businessId,
        string? businessTitle,
        CancellationToken cancellationToken = default,
        string? message = null)
    {
        var adminIds = await context.Users
            .Where(u => u.Role == Role.Admin || u.Role == Role.SuperAdmin)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        foreach (var adminId in adminIds)
        {
            if (adminId == actorId) continue;

            context.Notifications.Add(new Notification
            {
                UserId = adminId,
                Type = type,
                ActorId = actorId,
                BusinessId = businessId,
                BusinessTitle = businessTitle,
                Message = message,
            });
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
