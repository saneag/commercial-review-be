using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Intercon.Infrastructure.UnitTests;

public class ReportRepositoryCloseForBusinessTests : IDisposable
{
    private readonly SqliteTestDb _db = new();
    private readonly User _owner;
    private readonly User _reviewer;
    private readonly User _reporter;

    public ReportRepositoryCloseForBusinessTests()
    {
        _owner = _db.AddUser("owner");
        _reviewer = _db.AddUser("reviewer");
        _reporter = _db.AddUser("reporter");
    }

    private (Business Business, Comment Comment) AddBusinessWithReviewAndComment(string title)
    {
        var business = _db.AddBusiness(_owner, title);
        _db.Context.Reviews.Add(new Review { BusinessId = business.Id, AuthorId = _reviewer.Id, Grade = 4 });
        var comment = new Comment
        {
            Text = "Thanks",
            BusinessId = business.Id,
            ReviewAuthorId = _reviewer.Id,
            AuthorId = _owner.Id
        };
        _db.Context.Comments.Add(comment);
        _db.Context.SaveChanges();

        return (business, comment);
    }

    private Report AddReport(
        ReportTargetType type, int targetId, int? businessId = null, ReportStatus status = ReportStatus.Open)
    {
        var report = new Report
        {
            ReporterId = _reporter.Id,
            TargetType = type,
            TargetId = targetId,
            BusinessId = businessId,
            Reason = ReportReason.Spam,
            Status = status
        };
        _db.Context.Reports.Add(report);
        _db.Context.SaveChanges();

        return report;
    }

    private async Task<Report> Reload(Report report) =>
        await _db.Context.Reports.AsNoTracking().SingleAsync(x => x.Id == report.Id);

    [Fact]
    public async Task CloseOpenForBusiness_ResolvesReportsOnTheBusinessItsReviewsAndItsComments()
    {
        var (deleted, deletedComment) = AddBusinessWithReviewAndComment("Deleted");
        var (other, otherComment) = AddBusinessWithReviewAndComment("Other");

        var onBusiness = AddReport(ReportTargetType.Business, deleted.Id);
        var onReview = AddReport(ReportTargetType.Review, _reviewer.Id, deleted.Id);
        var onComment = AddReport(ReportTargetType.Comment, deletedComment.Id);
        var alreadyDismissed = AddReport(ReportTargetType.Business, deleted.Id, status: ReportStatus.Dismissed);

        var otherBusiness = AddReport(ReportTargetType.Business, other.Id);
        var otherReview = AddReport(ReportTargetType.Review, _reviewer.Id, other.Id);
        var otherCommentReport = AddReport(ReportTargetType.Comment, otherComment.Id);
        var onUser = AddReport(ReportTargetType.User, _reviewer.Id);

        await new ReportRepository(_db.Context).CloseOpenForBusinessAsync(
            deleted.Id, ReportResolution.ContentDeleted, _owner.Id, default);

        foreach (var report in new[] { onBusiness, onReview, onComment })
        {
            var closed = await Reload(report);
            Assert.Equal(ReportStatus.Resolved, closed.Status);
            Assert.Equal(ReportResolution.ContentDeleted, closed.Resolution);
            Assert.Equal(_owner.Id, closed.ResolvedById);
            Assert.NotNull(closed.ResolvedAt);
        }

        Assert.Equal(ReportStatus.Dismissed, (await Reload(alreadyDismissed)).Status);

        foreach (var report in new[] { otherBusiness, otherReview, otherCommentReport, onUser })
        {
            Assert.Equal(ReportStatus.Open, (await Reload(report)).Status);
        }
    }

    public void Dispose() => _db.Dispose();
}
