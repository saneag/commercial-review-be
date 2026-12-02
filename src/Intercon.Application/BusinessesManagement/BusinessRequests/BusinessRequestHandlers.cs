using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.CustomExceptions;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.DataTransferObjects.Business;
using Intercon.Application.DataTransferObjects.Files;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Pagination;

namespace Intercon.Application.BusinessesManagement.BusinessRequests;

internal static class BusinessRequestMapping
{
    public static BusinessDetailsDto ToDto(this Business business) => new(
        business.Id,
        business.OwnerId,
        business.Title,
        business.ShortDescription,
        business.FullDescription,
        business.Rating,
        business.Logo?.Path,
        business.GalleryPhotos.Select(x => new BusinessGalleryPhotoDto { Id = x.Id, Path = x.Path }),
        business.Address,
        business.ReviewsCount,
        (int)business.Category,
        (int)business.Status);

    public static async Task<Business> GetPendingAsync(
        this IBusinessRepository repository, int businessId, CancellationToken cancellationToken)
    {
        var business = await repository.GetBusinessByIdAsync(businessId, cancellationToken);

        if (business is null || business.Status != BusinessStatus.Pending)
        {
            throw new ValidationException("businessId", "The pending business request was not found");
        }

        return business;
    }
}

public sealed record GetPendingBusinessesQuery(PendingBusinessParameters Parameters)
    : IQuery<PaginatedResponse<BusinessRequestDto>>;

internal sealed class GetPendingBusinessesQueryHandler(IBusinessRepository businessRepository)
    : IQueryHandler<GetPendingBusinessesQuery, PaginatedResponse<BusinessRequestDto>>
{
    public async Task<PaginatedResponse<BusinessRequestDto>> Handle(
        GetPendingBusinessesQuery request,
        CancellationToken cancellationToken)
    {
        var pending = await businessRepository.GetPendingBusinessesAsync(request.Parameters, cancellationToken);

        return new PaginatedResponse<BusinessRequestDto>
        {
            CurrentPage = pending.CurrentPage,
            TotalPages = pending.TotalPages,
            PageSize = pending.PageSize,
            TotalCount = pending.TotalCount,
            HasPrevious = pending.HasPrevious,
            HasNext = pending.HasNext,
            Items = pending.Select(b => new BusinessRequestDto(
                b.ToDto(),
                $"{b.Owner.FirstName} {b.Owner.LastName}".Trim(),
                b.Owner.Email,
                b.CreatedDate)).ToList()
        };
    }
}

public sealed record ApproveBusinessCommand(int BusinessId, int AdminId) : ICommand;

internal sealed class ApproveBusinessCommandHandler(
    IBusinessRepository businessRepository,
    INotifier notifier) : ICommandHandler<ApproveBusinessCommand>
{
    public async Task Handle(ApproveBusinessCommand request, CancellationToken cancellationToken)
    {
        var business = await businessRepository.GetPendingAsync(request.BusinessId, cancellationToken);

        await businessRepository.SetBusinessStatusAsync(business.Id, BusinessStatus.Approved, cancellationToken);

        await notifier.NotifyAsync(
            business.OwnerId,
            NotificationType.BusinessApproved,
            request.AdminId,
            businessId: business.Id,
            businessTitle: business.Title,
            cancellationToken: cancellationToken);
    }
}

public sealed record RejectBusinessCommand(int BusinessId, int AdminId, string? Reason) : ICommand;

internal sealed class RejectBusinessCommandHandler(
    IBusinessRepository businessRepository,
    IBlobStorage blobStorage,
    INotifier notifier) : ICommandHandler<RejectBusinessCommand>
{
    public async Task Handle(RejectBusinessCommand request, CancellationToken cancellationToken)
    {
        var business = await businessRepository.GetPendingAsync(request.BusinessId, cancellationToken);

        var paths = await businessRepository.DeleteBusinessAsync(business.Id, cancellationToken);
        foreach (var path in paths) await blobStorage.DeleteAsync(path, cancellationToken);

        var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();

        await notifier.NotifyAsync(
            business.OwnerId,
            NotificationType.BusinessRejected,
            request.AdminId,
            businessTitle: business.Title,
            message: reason is { Length: > 500 } ? reason[..500] : reason,
            cancellationToken: cancellationToken);
    }
}

public sealed record CancelBusinessRequestCommand(int BusinessId, int UserId) : ICommand;

internal sealed class CancelBusinessRequestCommandHandler(
    IBusinessRepository businessRepository,
    IBlobStorage blobStorage,
    INotifier notifier) : ICommandHandler<CancelBusinessRequestCommand>
{
    public async Task Handle(CancelBusinessRequestCommand request, CancellationToken cancellationToken)
    {
        var business = await businessRepository.GetPendingAsync(request.BusinessId, cancellationToken);

        if (business.OwnerId != request.UserId)
        {
            throw new ValidationException("businessId", "You can only cancel your own request");
        }

        var paths = await businessRepository.DeleteBusinessAsync(business.Id, cancellationToken);
        foreach (var path in paths) await blobStorage.DeleteAsync(path, cancellationToken);

        await notifier.NotifyAsync(
            request.UserId,
            NotificationType.BusinessCancelled,
            actorId: null,
            businessTitle: business.Title,
            cancellationToken: cancellationToken);
    }
}
