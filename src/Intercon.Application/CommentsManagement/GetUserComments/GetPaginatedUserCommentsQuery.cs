using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.DataTransferObjects.Comment;
using Intercon.Application.Extensions.Mappers;
using Intercon.Domain.Pagination;

namespace Intercon.Application.CommentsManagement.GetUserComments;

public sealed record GetPaginatedUserCommentsQuery(int UserId, UserCommentParameters Parameters)
    : IQuery<PaginatedResponse<UserCommentDto>>;

internal sealed class GetPaginatedUserCommentsQueryHandler(ICommentRepository commentRepository)
    : IQueryHandler<GetPaginatedUserCommentsQuery, PaginatedResponse<UserCommentDto>>
{
    public async Task<PaginatedResponse<UserCommentDto>> Handle(
        GetPaginatedUserCommentsQuery request,
        CancellationToken cancellationToken)
    {
        var comments = await commentRepository.GetPaginatedByUserAsync(
            request.UserId,
            request.Parameters,
            cancellationToken);

        return new PaginatedResponse<UserCommentDto>
        {
            CurrentPage = comments.CurrentPage,
            TotalPages = comments.TotalPages,
            PageSize = comments.PageSize,
            TotalCount = comments.TotalCount,
            HasPrevious = comments.HasPrevious,
            HasNext = comments.HasNext,
            Items = comments.Select(x => x.ToUserCommentDto()).ToList()
        };
    }
}
