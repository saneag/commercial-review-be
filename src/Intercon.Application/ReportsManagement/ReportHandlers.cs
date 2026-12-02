using FluentValidation;
using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.BusinessesManagement.DeleteBusiness;
using Intercon.Application.CommentsManagement.DeleteComment;
using Intercon.Application.CustomExceptions;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.DataTransferObjects.Comment;
using Intercon.Application.DataTransferObjects.Report;
using Intercon.Application.Exceptions;
using Intercon.Application.ReviewsManagement.DeleteReview;
using Intercon.Application.UsersManagement;
using Intercon.Application.UsersManagement.BanUser;
using Intercon.Application.UsersManagement.TimeoutUser;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Pagination;
using MediatR;
using ValidationException = Intercon.Application.CustomExceptions.ValidationException;

namespace Intercon.Application.ReportsManagement;

public sealed record CreateReportCommand(
    int ReporterId,
    ReportTargetType TargetType,
    int TargetId,
    int? BusinessId,
    ReportReason Reason,
    string? Details) : ICommand;

public sealed class CreateReportCommandValidator : AbstractValidator<CreateReportCommand>
{
    public CreateReportCommandValidator()
    {
        RuleFor(x => x.TargetType).IsInEnum();
        RuleFor(x => x.Reason).IsInEnum();
        RuleFor(x => x.TargetId).GreaterThan(0);
        RuleFor(x => x.Details).MaximumLength(500);
        RuleFor(x => x.BusinessId)
            .NotNull()
            .When(x => x.TargetType == ReportTargetType.Review)
            .WithMessage("businessId is required when reporting a review");
    }
}

internal sealed class CreateReportCommandHandler(
    IReportRepository reportRepository,
    INotifier notifier) : ICommandHandler<CreateReportCommand>
{
    public async Task Handle(CreateReportCommand command, CancellationToken cancellationToken)
    {
        var businessId = command.TargetType == ReportTargetType.Review ? command.BusinessId : null;

        var target = await reportRepository.GetTargetAsync(command.TargetType, command.TargetId, businessId, cancellationToken)
                     ?? throw new NotFoundException("Report target");

        if (target.OwnerId == command.ReporterId)
        {
            throw new ValidationException("targetId", "You can not report yourself or your own content");
        }

        if (await reportRepository.OpenReportExistsAsync(
                command.ReporterId, command.TargetType, command.TargetId, businessId, cancellationToken))
        {
            throw new ConflictException("You have already reported this");
        }

        var details = string.IsNullOrWhiteSpace(command.Details) ? null : command.Details.Trim();

        await reportRepository.AddAsync(new Report
        {
            ReporterId = command.ReporterId,
            TargetType = command.TargetType,
            TargetId = command.TargetId,
            BusinessId = businessId,
            Reason = command.Reason,
            Details = details,
            Status = ReportStatus.Open,
            Resolution = ReportResolution.None
        }, cancellationToken);

        await notifier.NotifyAdminsAsync(
            NotificationType.ReportReceived,
            command.ReporterId,
            target.BusinessId,
            target.BusinessTitle ?? target.Title,
            cancellationToken,
            command.TargetType.ToString());
    }
}

public sealed record GetReportsQuery(ReportParameters Parameters) : IQuery<PaginatedResponse<ReportDto>>;

internal sealed class GetReportsQueryHandler(IReportRepository reportRepository)
    : IQueryHandler<GetReportsQuery, PaginatedResponse<ReportDto>>
{
    public async Task<PaginatedResponse<ReportDto>> Handle(GetReportsQuery query, CancellationToken cancellationToken)
    {
        var reports = await reportRepository.GetPagedAsync(query.Parameters, cancellationToken);

        return new PaginatedResponse<ReportDto>
        {
            CurrentPage = reports.CurrentPage,
            TotalPages = reports.TotalPages,
            PageSize = reports.PageSize,
            TotalCount = reports.TotalCount,
            HasPrevious = reports.HasPrevious,
            HasNext = reports.HasNext,
            Items = reports.ToList()
        };
    }
}

public sealed record GetOpenReportsCountQuery : IQuery<int>;

internal sealed class GetOpenReportsCountQueryHandler(IReportRepository reportRepository)
    : IQueryHandler<GetOpenReportsCountQuery, int>
{
    public Task<int> Handle(GetOpenReportsCountQuery query, CancellationToken cancellationToken) =>
        reportRepository.CountOpenAsync(cancellationToken);
}

public sealed record DismissReportCommand(int ReportId, int ActorId) : ICommand;

internal sealed class DismissReportCommandHandler(IReportRepository reportRepository)
    : ICommandHandler<DismissReportCommand>
{
    public async Task Handle(DismissReportCommand command, CancellationToken cancellationToken)
    {
        var report = await reportRepository.GetByIdAsync(command.ReportId, cancellationToken)
                     ?? throw new NotFoundException("Report");

        if (report.Status != ReportStatus.Open)
        {
            throw new ConflictException("This report is already closed");
        }

        await reportRepository.CloseAsync(
            report.Id, ReportStatus.Dismissed, ReportResolution.Dismissed, command.ActorId, cancellationToken);
    }
}

public sealed record ResolveReportCommand(
    int ReportId,
    int ActorId,
    Role ActorRole,
    ResolveReportAction Action,
    string? BanReason,
    int? DurationHours = null) : ICommand;

public sealed class ResolveReportCommandValidator : AbstractValidator<ResolveReportCommand>
{
    public ResolveReportCommandValidator()
    {
        RuleFor(x => x.Action).IsInEnum();
        RuleFor(x => x.BanReason).MaximumLength(500);
        RuleFor(x => x.BanReason).NotEmpty().When(x => x.Action == ResolveReportAction.TimeoutUser);
        RuleFor(x => x.DurationHours).Must(TimeoutDurations.IsAllowed)
            .When(x => x.Action == ResolveReportAction.TimeoutUser)
            .WithMessage(TimeoutDurations.InvalidMessage);
    }
}

internal sealed class ResolveReportCommandHandler(
    IReportRepository reportRepository,
    IMediator mediator) : ICommandHandler<ResolveReportCommand>
{
    public async Task Handle(ResolveReportCommand command, CancellationToken cancellationToken)
    {
        var report = await reportRepository.GetByIdAsync(command.ReportId, cancellationToken)
                     ?? throw new NotFoundException("Report");

        if (report.Status != ReportStatus.Open)
        {
            throw new ConflictException("This report is already closed");
        }

        if (command.Action == ResolveReportAction.DeleteContent)
        {
            await DeleteContentAsync(report, command, cancellationToken);
            await reportRepository.CloseAsync(
                report.Id, ReportStatus.Resolved, ReportResolution.ContentDeleted, command.ActorId, cancellationToken);
            return;
        }

        var target = await reportRepository.GetTargetAsync(report.TargetType, report.TargetId, report.BusinessId, cancellationToken)
                     ?? throw new NotFoundException("Report target");

        if (command.Action == ResolveReportAction.TimeoutUser)
        {
            await mediator.Send(
                new TimeoutUserCommand(command.ActorId, command.ActorRole, target.OwnerId, command.DurationHours, command.BanReason),
                cancellationToken);

            await reportRepository.CloseOpenForTargetAsync(
                report.TargetType, report.TargetId, report.BusinessId, ReportResolution.UserTimedOut, command.ActorId, cancellationToken);
            await reportRepository.CloseAsync(
                report.Id, ReportStatus.Resolved, ReportResolution.UserTimedOut, command.ActorId, cancellationToken);
            return;
        }

        var reason = string.IsNullOrWhiteSpace(command.BanReason)
            ? $"Banned after report #{report.Id}"
            : command.BanReason.Trim();

        await mediator.Send(new BanUserCommand(command.ActorId, command.ActorRole, target.OwnerId, reason), cancellationToken);

        await reportRepository.CloseOpenForTargetAsync(
            report.TargetType, report.TargetId, report.BusinessId, ReportResolution.UserBanned, command.ActorId, cancellationToken);
        await reportRepository.CloseAsync(
            report.Id, ReportStatus.Resolved, ReportResolution.UserBanned, command.ActorId, cancellationToken);
    }

    private async Task DeleteContentAsync(Report report, ResolveReportCommand command, CancellationToken cancellationToken)
    {
        switch (report.TargetType)
        {
            case ReportTargetType.Business:
                await mediator.Send(new DeleteBusinessCommand(report.TargetId, command.ActorId, true), cancellationToken);
                break;
            case ReportTargetType.Review:
                await mediator.Send(
                    new DeleteReviewCommand(report.BusinessId!.Value, report.TargetId, command.ActorId),
                    cancellationToken);
                break;
            case ReportTargetType.Comment:
                await mediator.Send(new DeleteCommentCommand(new DeleteCommentRequest
                {
                    Id = report.TargetId,
                    CurrentUserId = command.ActorId,
                    CurrentUserRole = command.ActorRole
                }), cancellationToken);
                break;
            default:
                throw new ValidationException("action", "Users can only be banned, not deleted");
        }
    }
}
