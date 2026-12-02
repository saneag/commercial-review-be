using Intercon.Application.Abstractions;
using Intercon.Application.BusinessesManagement.EditBusiness;
using Intercon.Application.BusinessesManagement.GetCurrentUserBusiness;
using Intercon.Application.DataTransferObjects.Business;
using Intercon.Application.DataTransferObjects.Statistics;
using Intercon.Application.Exceptions;
using Intercon.Application.StatisticsManagement.GetStatistics;
using Intercon.Domain.ComplexTypes;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Pagination;
using MediatR;
using NSubstitute;

namespace Intercon.Application.UnitTests.StatisticsManagement;

public class BusinessQueriesTests
{
    private readonly IStatisticsRepository _statistics = Substitute.For<IStatisticsRepository>();
    private readonly IBusinessRepository _businesses = Substitute.For<IBusinessRepository>();

    [Theory]
    [InlineData(Role.Businessman, 7)]
    [InlineData(Role.Admin, 7)]
    public async Task Statistics_AreScopedToCallerBusinesses(Role role, int expectedOwner)
    {
        _statistics.GetAsync(Arg.Any<int?>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new StatisticsDto(new StatisticsTotalsDto(0, 0, 0, 0), [], [], []));

        await new GetStatisticsQueryHandler(_statistics).Handle(new GetStatisticsQuery(7, role), default);

        await _statistics.Received(1).GetAsync(expectedOwner, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Statistics_SuperAdminSeesEverything_AndTrendHasTwelveMonths()
    {
        var thisMonth = DateTime.UtcNow.ToString("yyyy-MM");
        _statistics.GetAsync(Arg.Any<int?>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(new StatisticsDto(
                new StatisticsTotalsDto(0, 0, 0, 0), [], [new RatingTrendPointDto(thisMonth, 4.5, 2)], []));

        var result = await new GetStatisticsQueryHandler(_statistics).Handle(new GetStatisticsQuery(7, Role.SuperAdmin), default);

        await _statistics.Received(1).GetAsync(null, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        Assert.Equal(12, result.RatingTrend.Count);
        Assert.Equal(thisMonth, result.RatingTrend[^1].Month);
        Assert.Equal(2, result.RatingTrend[^1].ReviewsCount);
        Assert.Equal(0, result.RatingTrend[0].ReviewsCount);
    }

    [Fact]
    public async Task MyBusinesses_ReturnsPagedShape()
    {
        var parameters = new UserBusinessParameters { PageNumber = 2, PageSize = 1 };
        var business = new Business { Id = 3, OwnerId = 7, Title = "B", ShortDescription = "S", Address = new Address(), Status = BusinessStatus.Pending };
        _businesses.GetPaginatedByUserAsync(7, parameters, Arg.Any<CancellationToken>())
            .Returns(new PaginatedList<Business>([business], 3, 2, 1));

        var result = await new GetCurrentUserBusinessQueryHandler(_businesses)
            .Handle(new GetCurrentUserBusinessQuery(7, parameters), default);

        Assert.Equal(2, result.CurrentPage);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(3, result.TotalCount);
        Assert.True(result.HasNext && result.HasPrevious);
        Assert.Equal((int)BusinessStatus.Pending, Assert.Single(result.Items).Status);
    }

    [Fact]
    public async Task EditBusiness_RequiresOwnerOrAdmin()
    {
        _businesses.GetBusinessByIdAsync(3, Arg.Any<CancellationToken>()).Returns(new Business { Id = 3, OwnerId = 7 });
        var handler = new EditBusinessCommandHandler(_businesses, Substitute.For<IMediator>());
        var data = new EditBusinessRequest(null, null, null, null, null, null, null, null);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new EditBusinessCommand(8, 3, data, null), default));

        await handler.Handle(new EditBusinessCommand(8, 3, data, null, IsAdmin: true), default);
        await handler.Handle(new EditBusinessCommand(7, 3, data, null), default);

        await _businesses.Received(2).UpdateBusinessAsync(3, data, null, Arg.Any<CancellationToken>());
    }
}
