using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Domain.Enums;

namespace Intercon.Application.CommentsManagement.AddLike;

public sealed record AddCommentLikeCommand(int CommentId, int CurrentUserId) : ICommand<int>;

internal sealed class AddCommentLikeCommandHandler(
    ICommentLikeRepository commentLikeRepository,
    ICommentRepository commentRepository,
    IBusinessRepository businessRepository,
    INotifier notifier) : ICommandHandler<AddCommentLikeCommand, int>
{
    public async Task<int> Handle(AddCommentLikeCommand request, CancellationToken cancellationToken)
    {
        var result = await commentLikeRepository.Add(request.CommentId, request.CurrentUserId);

        var comment = await commentRepository.GetByIdAsync(request.CommentId, cancellationToken);
        if (comment is not null)
        {
            var business = await businessRepository.GetBusinessByIdAsync(comment.BusinessId, cancellationToken);

            await notifier.NotifyAsync(
                comment.AuthorId,
                NotificationType.CommentLiked,
                request.CurrentUserId,
                businessId: comment.BusinessId,
                businessTitle: business?.Title,
                reviewAuthorId: comment.ReviewAuthorId,
                commentId: comment.Id,
                dedupe: true,
                cancellationToken: cancellationToken);
        }

        return result;
    }
}
