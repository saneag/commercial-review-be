using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.Exceptions;
using Intercon.Domain.Enums;

namespace Intercon.Application.BusinessesManagement.DeleteBusiness;

public sealed record DeleteBusinessCommand(int BusinessId, int ActorId, bool IsAdmin) : ICommand;

internal sealed class DeleteBusinessCommandHandler(
    IBusinessRepository businessRepository,
    IReportRepository reportRepository,
    IBlobStorage blobStorage,
    INotifier notifier) : ICommandHandler<DeleteBusinessCommand>
{
    public async Task Handle(DeleteBusinessCommand command, CancellationToken cancellationToken)
    {
        var business = await businessRepository.GetBusinessByIdAsync(command.BusinessId, cancellationToken)
                       ?? throw new NotFoundException("Business");

        if (!command.IsAdmin && business.OwnerId != command.ActorId)
        {
            throw new ForbiddenException("You are not the owner of this business");
        }

        // Comment reports can only be matched through the business while its comments still exist.
        await reportRepository.CloseOpenForBusinessAsync(
            business.Id,
            ReportResolution.ContentDeleted,
            business.OwnerId == command.ActorId ? null : command.ActorId,
            cancellationToken);

        var paths = await businessRepository.DeleteBusinessAsync(business.Id, cancellationToken);
        foreach (var path in paths) await blobStorage.DeleteAsync(path, cancellationToken);

        await notifier.NotifyAsync(
            business.OwnerId,
            NotificationType.ContentRemoved,
            command.ActorId,
            businessTitle: business.Title,
            message: "business",
            cancellationToken: cancellationToken);
    }
}
