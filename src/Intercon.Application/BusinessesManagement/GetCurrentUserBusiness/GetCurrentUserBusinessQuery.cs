using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.DataTransferObjects.Business;
using Intercon.Application.DataTransferObjects.Files;
using Intercon.Application.Extensions.Mappers;
using Intercon.Domain.Pagination;

namespace Intercon.Application.BusinessesManagement.GetCurrentUserBusiness;

public sealed record GetCurrentUserBusinessQuery(int UserId, UserBusinessParameters Parameters)
    : IQuery<PaginatedResponse<BusinessDetailsDto>>;

public sealed class GetCurrentUserBusinessQueryHandler
    (IBusinessRepository businessRepository) : IQueryHandler<GetCurrentUserBusinessQuery, PaginatedResponse<BusinessDetailsDto>>
{
    public async Task<PaginatedResponse<BusinessDetailsDto>> Handle(GetCurrentUserBusinessQuery request,
        CancellationToken cancellationToken)
    {
        var businesses = await businessRepository.GetPaginatedByUserAsync(
            request.UserId, request.Parameters, cancellationToken);

        return new PaginatedResponse<BusinessDetailsDto>
        {
            CurrentPage = businesses.CurrentPage,
            TotalPages = businesses.TotalPages,
            PageSize = businesses.PageSize,
            TotalCount = businesses.TotalCount,
            HasPrevious = businesses.HasPrevious,
            HasNext = businesses.HasNext,
            Items = businesses.Select(business => new BusinessDetailsDto(
                business.Id,
                business.OwnerId,
                business.Title,
                business.ShortDescription,
                business.FullDescription,
                business.Rating,
                business.LogoId is not null ? business.Logo?.Path : null,
                business.GalleryPhotos.Select(x => new BusinessGalleryPhotoDto
                {
                    Id = x.Id,
                    Path = x.Path
                }),
                business.Address,
                business.ReviewsCount,
                (int)business.Category,
                (int)business.Status)).ToList()
        };
    }
}
