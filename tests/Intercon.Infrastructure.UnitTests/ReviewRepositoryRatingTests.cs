using Intercon.Domain.Entities;
using Intercon.Infrastructure.Repositories;

namespace Intercon.Infrastructure.UnitTests;

public class ReviewRepositoryRatingTests : IDisposable
{
    private readonly SqliteTestDb _db = new();

    [Fact]
    public async Task DeleteReview_RemovingTheLastReview_ResetsRatingToZero()
    {
        var owner = _db.AddUser("owner");
        var reviewer = _db.AddUser("reviewer");
        var business = _db.AddBusiness(owner, "Cafe");
        _db.Context.Reviews.Add(new Review { BusinessId = business.Id, AuthorId = reviewer.Id, Grade = 4 });
        _db.Context.SaveChanges();
        var repository = new ReviewRepository(_db.Context);

        await repository.DeleteReviewAsync(business.Id, reviewer.Id, default);

        var updated = _db.Context.Businesses.Single(x => x.Id == business.Id);
        Assert.Equal(0f, updated.Rating);
        Assert.Equal(0u, updated.ReviewsCount);
    }

    public void Dispose() => _db.Dispose();
}
