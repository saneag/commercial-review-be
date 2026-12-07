using Intercon.Application.Abstractions;
using Intercon.Application.BusinessesManagement.DeleteBusiness;
using Intercon.Application.CommentsManagement.DeleteComment;
using Intercon.Application.CustomExceptions;
using Intercon.Application.DataTransferObjects.Comment;
using Intercon.Application.DataTransferObjects.Report;
using Intercon.Application.Exceptions;
using Intercon.Application.ReportsManagement;
using Intercon.Application.ReviewsManagement.DeleteReview;
using Intercon.Application.UsersManagement.BanUser;
using Intercon.Application.UsersManagement.TimeoutUser;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using MediatR;
using NSubstitute;

namespace Intercon.Application.UnitTests.ReportManagement;

public class ReportCommandTests
{
    private readonly IReportRepository _reports = Substitute.For<IReportRepository>();
    private readonly INotifier _notifier = Substitute.For<INotifier>();
    private readonly IMediator _mediator = Substitute.For<IMediator>();

    private void Target(ReportTargetType type, int targetId, int ownerId, int? businessId = null) =>
        _reports.GetTargetAsync(type, targetId, businessId, Arg.Any<CancellationToken>())
            .Returns(new ReportTarget(ownerId, "Owner", "Title", "Text", businessId, "Biz"));

    [Fact]
    public async Task Create_RejectsSelfReport()
    {
        Target(ReportTargetType.Business, 10, ownerId: 1);
        var handler = new CreateReportCommandHandler(_reports, _notifier);

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            new CreateReportCommand(1, ReportTargetType.Business, 10, null, ReportReason.Spam, null), default));
    }

    [Fact]
    public async Task Create_RejectsDuplicateOpenReport()
    {
        Target(ReportTargetType.Comment, 7, ownerId: 2);
        _reports.OpenReportExistsAsync(1, ReportTargetType.Comment, 7, null, Arg.Any<CancellationToken>()).Returns(true);
        var handler = new CreateReportCommandHandler(_reports, _notifier);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new CreateReportCommand(1, ReportTargetType.Comment, 7, null, ReportReason.Offensive, null), default));
        await _reports.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Create_StoresReportAndNotifiesAdmins()
    {
        Target(ReportTargetType.Review, 2, ownerId: 2, businessId: 9);
        var handler = new CreateReportCommandHandler(_reports, _notifier);

        await handler.Handle(
            new CreateReportCommand(1, ReportTargetType.Review, 2, 9, ReportReason.Fake, " rude "), default);

        await _reports.Received(1).AddAsync(
            Arg.Is<Report>(r => r.BusinessId == 9 && r.Details == "rude" && r.Status == ReportStatus.Open),
            Arg.Any<CancellationToken>());
        await _notifier.Received(1).NotifyAdminsAsync(
            NotificationType.ReportReceived, 1, 9, "Biz", Arg.Any<CancellationToken>(), "Review");
    }

    [Fact]
    public async Task Create_UnknownTarget_IsNotFound()
    {
        var handler = new CreateReportCommandHandler(_reports, _notifier);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new CreateReportCommand(1, ReportTargetType.User, 99, null, ReportReason.Spam, null), default));
    }

    private void OpenReport(ReportTargetType type, int targetId, int? businessId = null) =>
        _reports.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(new Report
        {
            Id = 4,
            TargetType = type,
            TargetId = targetId,
            BusinessId = businessId,
            Status = ReportStatus.Open
        });

    [Fact]
    public async Task Resolve_DeleteContent_DeletesReviewAndClosesReport()
    {
        OpenReport(ReportTargetType.Review, 2, 9);
        var handler = new ResolveReportCommandHandler(_reports, _mediator);

        await handler.Handle(new ResolveReportCommand(4, 1, Role.Admin, ResolveReportAction.DeleteContent, null), default);

        await _mediator.Received(1).Send(
            Arg.Is<DeleteReviewCommand>(c => c.businessId == 9 && c.userId == 2 && c.ActorId == 1),
            Arg.Any<CancellationToken>());
        await _reports.Received(1).CloseAsync(
            4, ReportStatus.Resolved, ReportResolution.ContentDeleted, 1, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Resolve_DeleteContent_ForBusinessAndComment_UsesMatchingCommands()
    {
        var handler = new ResolveReportCommandHandler(_reports, _mediator);

        OpenReport(ReportTargetType.Business, 3);
        await handler.Handle(new ResolveReportCommand(4, 1, Role.Admin, ResolveReportAction.DeleteContent, null), default);
        OpenReport(ReportTargetType.Comment, 8);
        await handler.Handle(new ResolveReportCommand(4, 1, Role.Admin, ResolveReportAction.DeleteContent, null), default);

        await _mediator.Received(1).Send(Arg.Is<DeleteBusinessCommand>(c => c.BusinessId == 3 && c.IsAdmin), Arg.Any<CancellationToken>());
        await _mediator.Received(1).Send(
            Arg.Is<DeleteCommentCommand>(c => c.DeleteCommentRequest.Id == 8 && c.DeleteCommentRequest.CurrentUserRole == Role.Admin),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Resolve_DeleteContent_OfUserTarget_IsRejected()
    {
        OpenReport(ReportTargetType.User, 5);
        var handler = new ResolveReportCommandHandler(_reports, _mediator);

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            new ResolveReportCommand(4, 1, Role.Admin, ResolveReportAction.DeleteContent, null), default));
    }

    [Fact]
    public async Task Resolve_BanUser_BansContentOwner()
    {
        OpenReport(ReportTargetType.Comment, 8);
        Target(ReportTargetType.Comment, 8, ownerId: 6);
        var handler = new ResolveReportCommandHandler(_reports, _mediator);

        await handler.Handle(new ResolveReportCommand(4, 1, Role.Admin, ResolveReportAction.BanUser, "abuse"), default);

        await _mediator.Received(1).Send(
            Arg.Is<BanUserCommand>(c => c.UserId == 6 && c.Reason == "abuse" && c.ActorRole == Role.Admin),
            Arg.Any<CancellationToken>());
        await _reports.Received(1).CloseAsync(
            4, ReportStatus.Resolved, ReportResolution.UserBanned, 1, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Resolve_TimeoutUser_TimesOutOwnerAndClosesReports()
    {
        OpenReport(ReportTargetType.Comment, 8);
        Target(ReportTargetType.Comment, 8, ownerId: 6);
        var handler = new ResolveReportCommandHandler(_reports, _mediator);

        await handler.Handle(
            new ResolveReportCommand(4, 1, Role.Admin, ResolveReportAction.TimeoutUser, "abuse", 24), default);

        await _mediator.Received(1).Send(
            Arg.Is<TimeoutUserCommand>(c => c.UserId == 6 && c.Reason == "abuse" && c.DurationHours == 24 && c.ActorRole == Role.Admin),
            Arg.Any<CancellationToken>());
        await _mediator.DidNotReceive().Send(Arg.Any<BanUserCommand>(), Arg.Any<CancellationToken>());
        await _reports.Received(1).CloseAsync(
            4, ReportStatus.Resolved, ReportResolution.UserTimedOut, 1, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(null, 24, false)]
    [InlineData("abuse", 5, false)]
    [InlineData("abuse", null, true)]
    [InlineData("abuse", 720, true)]
    public void ResolveValidator_TimeoutUser_RequiresReasonAndValidDuration(string? reason, int? hours, bool valid)
    {
        var result = new ResolveReportCommandValidator()
            .Validate(new ResolveReportCommand(4, 1, Role.Admin, ResolveReportAction.TimeoutUser, reason, hours));

        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public async Task ClosedReport_CannotBeResolvedOrDismissed()
    {
        _reports.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(new Report { Id = 4, Status = ReportStatus.Dismissed });

        await Assert.ThrowsAsync<ConflictException>(() => new DismissReportCommandHandler(_reports)
            .Handle(new DismissReportCommand(4, 1), default));
        await Assert.ThrowsAsync<ConflictException>(() => new ResolveReportCommandHandler(_reports, _mediator)
            .Handle(new ResolveReportCommand(4, 1, Role.Admin, ResolveReportAction.BanUser, null), default));
    }

    [Fact]
    public async Task Dismiss_ClosesAsDismissed()
    {
        OpenReport(ReportTargetType.Business, 3);

        await new DismissReportCommandHandler(_reports).Handle(new DismissReportCommand(4, 1), default);

        await _reports.Received(1).CloseAsync(
            4, ReportStatus.Dismissed, ReportResolution.Dismissed, 1, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteComment_AllowsAdminForOthersContent_ButNotViewer()
    {
        var comments = Substitute.For<ICommentRepository>();
        comments.GetByIdAsync(8, Arg.Any<CancellationToken>()).Returns(new Comment { AuthorId = 2, BusinessId = 9 });
        var handler = new DeleteCommentCommandHandler(
            comments, Substitute.For<IBusinessRepository>(), _reports, _notifier);

        await handler.Handle(new DeleteCommentCommand(
            new DeleteCommentRequest { Id = 8, CurrentUserId = 1, CurrentUserRole = Role.Admin }), default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(new DeleteCommentCommand(
            new DeleteCommentRequest { Id = 8, CurrentUserId = 1, CurrentUserRole = Role.Businessman }), default));

        await comments.Received(1).DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
        await _notifier.Received(1).NotifyAsync(
            2, NotificationType.ContentRemoved, 1, Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<int?>(),
            Arg.Any<int?>(), "comment", Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }
}
