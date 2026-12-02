using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.DataTransferObjects.Statistics;
using Intercon.Domain.Enums;

namespace Intercon.Application.StatisticsManagement.GetStatistics;

public sealed record GetStatisticsQuery(int UserId, Role Role) : IQuery<StatisticsDto>;

internal sealed class GetStatisticsQueryHandler(IStatisticsRepository statisticsRepository)
    : IQueryHandler<GetStatisticsQuery, StatisticsDto>
{
    private const int TrendMonths = 12;

    public async Task<StatisticsDto> Handle(GetStatisticsQuery query, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var firstMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-(TrendMonths - 1));

        var statistics = await statisticsRepository.GetAsync(
            query.Role == Role.SuperAdmin ? null : query.UserId,
            firstMonth,
            cancellationToken);

        var trendByMonth = statistics.RatingTrend.ToDictionary(x => x.Month);
        var trend = Enumerable.Range(0, TrendMonths)
            .Select(i => firstMonth.AddMonths(i).ToString("yyyy-MM"))
            .Select(month => trendByMonth.TryGetValue(month, out var point) ? point : new RatingTrendPointDto(month, 0, 0))
            .ToList();

        return statistics with { RatingTrend = trend };
    }
}
