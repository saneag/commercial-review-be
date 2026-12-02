using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Domain.Enums;

namespace Intercon.Application.ReviewsManagement.DeleteReview;

public sealed record DeleteReviewCommand(int businessId, int userId, int? ActorId = null) : ICommand;

internal sealed class DeleteReviewCommandHandler(
    IReviewRepository reviewRepository,
    IBusinessRepository businessRepository,
    IReportRepository reportRepository,
    INotifier notifier) : ICommandHandler<DeleteReviewCommand>
{
    public async Task Handle(DeleteReviewCommand command, CancellationToken cancellationToken)
    {
        await reviewRepository.DeleteReviewAsync(command.businessId, command.userId, cancellationToken);

        var moderator = command.ActorId is not null && command.ActorId != command.userId ? command.ActorId : null;

        await reportRepository.CloseOpenForTargetAsync(
            ReportTargetType.Review, command.userId, command.businessId, ReportResolution.ContentDeleted, moderator, cancellationToken);

        if (moderator is null) return;

        var business = await businessRepository.GetBusinessByIdAsync(command.businessId, cancellationToken);

        await notifier.NotifyAsync(
            command.userId,
            NotificationType.ContentRemoved,
            moderator,
            businessId: command.businessId,
            businessTitle: business?.Title,
            message: "review",
            cancellationToken: cancellationToken);
    }
}
