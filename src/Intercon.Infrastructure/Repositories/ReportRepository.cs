using Intercon.Application.Abstractions;
using Intercon.Application.DataTransferObjects.Report;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Pagination;
using Intercon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Intercon.Infrastructure.Repositories;

public class ReportRepository(InterconDbContext context) : IReportRepository
{
    public async Task<ReportTarget?> GetTargetAsync(
        ReportTargetType type, int targetId, int? businessId, CancellationToken cancellationToken)
    {
        switch (type)
        {
            case ReportTargetType.Business:
                return await context.Businesses
                    .Where(x => x.Id == targetId)
                    .Select(x => new ReportTarget(
                        x.OwnerId, x.Owner.FirstName + " " + x.Owner.LastName, x.Title, x.ShortDescription, x.Id, x.Title))
                    .FirstOrDefaultAsync(cancellationToken);

            case ReportTargetType.Review:
                return await context.Reviews
                    .Where(x => x.AuthorId == targetId && x.BusinessId == businessId)
                    .Select(x => new ReportTarget(
                        x.AuthorId, x.Author.FirstName + " " + x.Author.LastName, x.Business.Title, x.ReviewText, x.BusinessId, x.Business.Title))
                    .FirstOrDefaultAsync(cancellationToken);

            case ReportTargetType.Comment:
                return await context.Comments
                    .Where(x => x.Id == targetId)
                    .Select(x => new ReportTarget(
                        x.AuthorId, x.Author.FirstName + " " + x.Author.LastName, x.Business.Title, x.Text, x.BusinessId, x.Business.Title))
                    .FirstOrDefaultAsync(cancellationToken);

            case ReportTargetType.User:
                return await context.Users
                    .Where(x => x.Id == targetId)
                    .Select(x => new ReportTarget(
                        x.Id, x.FirstName + " " + x.LastName, x.FirstName + " " + x.LastName, x.Email, null, null))
                    .FirstOrDefaultAsync(cancellationToken);

            default:
                return null;
        }
    }

    public async Task<bool> OpenReportExistsAsync(
        int reporterId, ReportTargetType type, int targetId, int? businessId, CancellationToken cancellationToken)
    {
        return await context.Reports.AnyAsync(
            x => x.ReporterId == reporterId
                 && x.Status == ReportStatus.Open
                 && x.TargetType == type
                 && x.TargetId == targetId
                 && x.BusinessId == businessId,
            cancellationToken);
    }

    public async Task AddAsync(Report report, CancellationToken cancellationToken)
    {
        await context.Reports.AddAsync(report, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Report?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await context.Reports.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<PaginatedList<ReportDto>> GetPagedAsync(ReportParameters parameters, CancellationToken cancellationToken)
    {
        var reports = context.Reports.AsNoTracking().AsQueryable();

        if (parameters.Status.HasValue)
        {
            reports = reports.Where(x => x.Status == parameters.Status.Value);
        }

        if (parameters.TargetType.HasValue)
        {
            reports = reports.Where(x => x.TargetType == parameters.TargetType.Value);
        }

        var count = await reports.CountAsync(cancellationToken);

        var page = await reports
            .OrderByDescending(x => x.CreatedDate)
            .ThenByDescending(x => x.Id)
            .Skip((parameters.PageNumber - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .Select(x => new
            {
                Report = x,
                ReporterName = x.Reporter.FirstName + " " + x.Reporter.LastName
            })
            .ToListAsync(cancellationToken);

        var items = new List<ReportDto>();
        foreach (var row in page)
        {
            var r = row.Report;
            var target = await GetTargetAsync(r.TargetType, r.TargetId, r.BusinessId, cancellationToken);

            items.Add(new ReportDto(
                r.Id,
                (int)r.TargetType,
                r.TargetId,
                r.BusinessId,
                (int)r.Reason,
                r.Details,
                (int)r.Status,
                (int)r.Resolution,
                new ReportReporterDto(r.ReporterId, row.ReporterName.Trim()),
                new ReportTargetPreviewDto(target?.Title, target?.Text, target?.OwnerId, target?.OwnerName?.Trim()),
                r.CreatedDate));
        }

        return new PaginatedList<ReportDto>(items, count, parameters.PageNumber, parameters.PageSize);
    }

    public async Task<int> CountOpenAsync(CancellationToken cancellationToken)
    {
        return await context.Reports.CountAsync(x => x.Status == ReportStatus.Open, cancellationToken);
    }

    public async Task CloseAsync(
        int id, ReportStatus status, ReportResolution resolution, int resolvedById, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        await context.Reports
            .Where(x => x.Id == id && x.Status == ReportStatus.Open)
            .ExecuteUpdateAsync(
                x => x.SetProperty(r => r.Status, status)
                      .SetProperty(r => r.Resolution, resolution)
                      .SetProperty(r => r.ResolvedById, (int?)resolvedById)
                      .SetProperty(r => r.ResolvedAt, (DateTime?)now)
                      .SetProperty(r => r.UpdatedDate, now),
                cancellationToken);
    }

    public async Task CloseOpenForTargetAsync(
        ReportTargetType type, int targetId, int? businessId, ReportResolution resolution, int? resolvedById, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        await context.Reports
            .Where(x => x.Status == ReportStatus.Open
                        && x.TargetType == type
                        && x.TargetId == targetId
                        && x.BusinessId == (type == ReportTargetType.Review ? businessId : null))
            .ExecuteUpdateAsync(
                x => x.SetProperty(r => r.Status, ReportStatus.Resolved)
                      .SetProperty(r => r.Resolution, resolution)
                      .SetProperty(r => r.ResolvedById, resolvedById)
                      .SetProperty(r => r.ResolvedAt, (DateTime?)now)
                      .SetProperty(r => r.UpdatedDate, now),
                cancellationToken);
    }

    public async Task CloseOpenForBusinessAsync(
        int businessId, ReportResolution resolution, int? resolvedById, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var commentIds = context.Comments.Where(c => c.BusinessId == businessId).Select(c => c.Id);

        await context.Reports
            .Where(x => x.Status == ReportStatus.Open
                        && ((x.TargetType == ReportTargetType.Business && x.TargetId == businessId)
                            || (x.TargetType == ReportTargetType.Review && x.BusinessId == businessId)
                            || (x.TargetType == ReportTargetType.Comment && commentIds.Contains(x.TargetId))))
            .ExecuteUpdateAsync(
                x => x.SetProperty(r => r.Status, ReportStatus.Resolved)
                      .SetProperty(r => r.Resolution, resolution)
                      .SetProperty(r => r.ResolvedById, resolvedById)
                      .SetProperty(r => r.ResolvedAt, (DateTime?)now)
                      .SetProperty(r => r.UpdatedDate, now),
                cancellationToken);
    }
}
