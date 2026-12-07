using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects.Comment;
using Intercon.Application.Exceptions;
using Intercon.Domain.Enums;

namespace Intercon.Application.CommentsManagement.DeleteComment;

public sealed record DeleteCommentCommand(DeleteCommentRequest DeleteCommentRequest) : ICommand;

internal sealed class DeleteCommentCommandHandler(
    ICommentRepository commentRepository,
    IBusinessRepository businessRepository,
    IReportRepository reportRepository,
    INotifier notifier) : ICommandHandler<DeleteCommentCommand>
{
    public async Task Handle(DeleteCommentCommand command, CancellationToken cancellationToken)
    {
        var comment = await commentRepository.GetByIdAsync(command.DeleteCommentRequest.Id, cancellationToken);

        if (comment == null) return;

        var userId = command.DeleteCommentRequest.CurrentUserId;
        var userRole = command.DeleteCommentRequest.CurrentUserRole;

        if (comment.AuthorId != userId
            && userRole is not (Role.Admin or Role.SuperAdmin))
        {
            throw new ForbiddenException("You are not the author of this comment");
        }

        await commentRepository.DeleteAsync(comment.Id, cancellationToken);

        var moderator = comment.AuthorId != userId ? userId : (int?)null;

        await reportRepository.CloseOpenForTargetAsync(
            ReportTargetType.Comment, comment.Id, null, ReportResolution.ContentDeleted, moderator, cancellationToken);

        if (moderator is null) return;

        var business = await businessRepository.GetBusinessByIdAsync(comment.BusinessId, cancellationToken);

        await notifier.NotifyAsync(
            comment.AuthorId,
            NotificationType.ContentRemoved,
            moderator,
            businessId: comment.BusinessId,
            businessTitle: business?.Title,
            message: "comment",
            cancellationToken: cancellationToken);
    }
}
