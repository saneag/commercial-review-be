using Intercon.Domain.Enums;

namespace Intercon.Application.DataTransferObjects.Report;

public enum ResolveReportAction
{
    DeleteContent = 0,
    BanUser = 1,
    TimeoutUser = 2
}

public record CreateReportRequest(
    ReportTargetType TargetType,
    int TargetId,
    ReportReason Reason,
    string? Details,
    int? BusinessId);

public record ResolveReportRequest(ResolveReportAction Action, string? BanReason, int? DurationHours = null);

public record ReportReporterDto(int Id, string Name);

public record ReportTargetPreviewDto(string? Title, string? Text, int? OwnerId, string? OwnerName);

public record ReportDto(
    int Id,
    int TargetType,
    int TargetId,
    int? BusinessId,
    int Reason,
    string? Details,
    int Status,
    int Resolution,
    ReportReporterDto Reporter,
    ReportTargetPreviewDto TargetPreview,
    DateTime CreatedAt);
