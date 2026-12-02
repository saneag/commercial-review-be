namespace Intercon.Application.DataTransferObjects.Statistics;

public record StatisticsTotalsDto(int Businesses, int Reviews, int Likes, double AverageRating);

public record BusinessStatisticsDto(int Id, string Title, float Rating, int ReviewsCount, int Likes);

public record RatingTrendPointDto(string Month, double AverageRating, int ReviewsCount);

public record RecentReviewDto(
    int BusinessId,
    string BusinessTitle,
    int AuthorId,
    string AuthorName,
    int Rating,
    string? Text,
    DateTime CreatedDate);

public record StatisticsDto(
    StatisticsTotalsDto Totals,
    IReadOnlyList<BusinessStatisticsDto> Businesses,
    IReadOnlyList<RatingTrendPointDto> RatingTrend,
    IReadOnlyList<RecentReviewDto> RecentReviews);
