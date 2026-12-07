using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Domain.Enums;

namespace Intercon.Application.ReviewsManagement.AddLike;

public sealed record AddReviewLikeCommand(int BusinessId, int ReviewAuthorId, int CurrentUserId)
    : ICommand<int>;

internal sealed class AddReviewLikeCommandHandler(
    IReviewLikeRepository reviewLikeRepository,
    IBusinessRepository businessRepository,
    INotifier notifier)
    : ICommandHandler<AddReviewLikeCommand, int>
{
    public async Task<int> Handle(AddReviewLikeCommand request, CancellationToken cancellationToken)
    {
        var result = await reviewLikeRepository.Add(request.BusinessId, request.ReviewAuthorId, request.CurrentUserId);

        var business = await businessRepository.GetBusinessByIdAsync(request.BusinessId, cancellationToken);

        await notifier.NotifyAsync(
            request.ReviewAuthorId,
            NotificationType.ReviewLiked,
            request.CurrentUserId,
            businessId: request.BusinessId,
            businessTitle: business?.Title,
            reviewAuthorId: request.ReviewAuthorId,
            dedupe: true,
            cancellationToken: cancellationToken);

        return result;
    }
}
