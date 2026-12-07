using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects.Comment;
using Intercon.Application.Exceptions;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;

namespace Intercon.Application.CommentsManagement.AddComment;

public sealed record AddCommentCommand(AddCommentDto CommentDto) : ICommand;

internal sealed class AddCommentCommandHandler : ICommandHandler<AddCommentCommand>
{
    public AddCommentCommandHandler(ICommentRepository commentRepository, IBusinessRepository businessRepository, INotifier notifier)
    {
        _commentRepository = commentRepository;
        _businessRepository = businessRepository;
        _notifier = notifier;
    }

    private readonly INotifier _notifier;

    private readonly ICommentRepository _commentRepository;
    private readonly IBusinessRepository _businessRepository;

    public async Task Handle(AddCommentCommand request, CancellationToken cancellationToken)
    {
        var dateNow = DateTime.UtcNow;

        var comment = new Comment
        {
            Text = request.CommentDto.Text,
            IsCommentOfBusinessOwner = await _businessRepository.UserOwnsBusinessAsync(request.CommentDto.AuthorId, request.CommentDto.BusinessId, cancellationToken),
            BusinessId = request.CommentDto.BusinessId,
            ReviewAuthorId = request.CommentDto.ReviewAuthorId,
            AuthorId = request.CommentDto.AuthorId,
            CreatedDate = dateNow,
            UpdatedDate = dateNow
        };

        var result = await _commentRepository.AddAsync(comment, cancellationToken);

        if (!result) throw new InternalException();

        var business = await _businessRepository.GetBusinessByIdAsync(comment.BusinessId, cancellationToken);

        await _notifier.NotifyAsync(
            comment.ReviewAuthorId,
            NotificationType.ReviewCommented,
            comment.AuthorId,
            businessId: comment.BusinessId,
            businessTitle: business?.Title,
            reviewAuthorId: comment.ReviewAuthorId,
            commentId: comment.Id,
            cancellationToken: cancellationToken);
    }
}
