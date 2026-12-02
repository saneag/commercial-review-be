using Intercon.Application.DataTransferObjects.Report;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Pagination;

namespace Intercon.Application.Abstractions;

public record ReportTarget(
    int OwnerId,
    string OwnerName,
    string? Title,
    string? Text,
    int? BusinessId,
    string? BusinessTitle);

public interface IReportRepository
{
    Task<ReportTarget?> GetTargetAsync(ReportTargetType type, int targetId, int? businessId, CancellationToken cancellationToken);
    Task<bool> OpenReportExistsAsync(int reporterId, ReportTargetType type, int targetId, int? businessId, CancellationToken cancellationToken);
    Task AddAsync(Report report, CancellationToken cancellationToken);
    Task<Report?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<PaginatedList<ReportDto>> GetPagedAsync(ReportParameters parameters, CancellationToken cancellationToken);
    Task<int> CountOpenAsync(CancellationToken cancellationToken);
    Task CloseAsync(int id, ReportStatus status, ReportResolution resolution, int resolvedById, CancellationToken cancellationToken);
    Task CloseOpenForTargetAsync(ReportTargetType type, int targetId, int? businessId, ReportResolution resolution, int? resolvedById, CancellationToken cancellationToken);
    // Closes open reports on a business, its reviews and the comments under them. Call before deleting the business.
    Task CloseOpenForBusinessAsync(int businessId, ReportResolution resolution, int? resolvedById, CancellationToken cancellationToken);
}
