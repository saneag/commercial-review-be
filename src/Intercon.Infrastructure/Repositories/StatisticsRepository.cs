using Intercon.Application.Abstractions;
using Intercon.Application.DataTransferObjects.Statistics;
using Intercon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Intercon.Infrastructure.Repositories;

public class StatisticsRepository(InterconDbContext context) : IStatisticsRepository
{
    public async Task<StatisticsDto> GetAsync(int? ownerId, DateTime trendStartUtc, CancellationToken cancellationToken)
    {
        var businesses = context.Businesses.AsNoTracking()
            .Where(b => ownerId == null || b.OwnerId == ownerId);
        var reviews = context.Reviews.AsNoTracking()
            .Where(r => ownerId == null || r.Business.OwnerId == ownerId);
        var likes = context.ReviewLikes.AsNoTracking()
            .Where(l => ownerId == null || l.Review.Business.OwnerId == ownerId);

        var businessCount = await businesses.CountAsync(cancellationToken);
        var reviewCount = await reviews.CountAsync(cancellationToken);
        var likeCount = await likes.CountAsync(cancellationToken);
        var average = reviewCount == 0 ? 0d : await reviews.AverageAsync(r => (double)r.Grade, cancellationToken);

        var likesByBusiness = await likes
            .GroupBy(l => l.Review.BusinessId)
            .Select(g => new { BusinessId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.BusinessId, x => x.Count, cancellationToken);

        var businessRows = (await businesses
                .OrderByDescending(b => b.ReviewsCount)
                .ThenBy(b => b.Title)
                .Select(b => new { b.Id, b.Title, b.Rating, b.ReviewsCount })
                .ToListAsync(cancellationToken))
            .Select(b => new BusinessStatisticsDto(
                b.Id, b.Title, b.Rating, (int)b.ReviewsCount, likesByBusiness.GetValueOrDefault(b.Id)))
            .ToList();

        var trend = (await reviews
                .Where(r => r.CreatedDate >= trendStartUtc)
                .GroupBy(r => new { r.CreatedDate.Year, r.CreatedDate.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Average = g.Average(r => (double)r.Grade), Count = g.Count() })
                .ToListAsync(cancellationToken))
            .Select(g => new RatingTrendPointDto($"{g.Year:D4}-{g.Month:D2}", Math.Round(g.Average, 2), g.Count))
            .ToList();

        var recent = await reviews
            .OrderByDescending(r => r.CreatedDate)
            .Take(10)
            .Select(r => new RecentReviewDto(
                r.BusinessId,
                r.Business.Title,
                r.AuthorId,
                r.Author.FirstName + " " + r.Author.LastName,
                r.Grade,
                r.ReviewText,
                r.CreatedDate))
            .ToListAsync(cancellationToken);

        return new StatisticsDto(
            new StatisticsTotalsDto(businessCount, reviewCount, likeCount, Math.Round(average, 2)),
            businessRows,
            trend,
            recent);
    }
}
