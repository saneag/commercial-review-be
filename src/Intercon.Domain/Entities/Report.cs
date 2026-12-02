using Intercon.Domain.Abstractions;
using Intercon.Domain.Enums;

namespace Intercon.Domain.Entities;

public class Report : Entity, IEntity
{
    public int Id { get; init; }
    public int ReporterId { get; set; }
    public ReportTargetType TargetType { get; set; }
    // For reviews TargetId is the review author id and BusinessId is required (reviews have a composite key).
    public int TargetId { get; set; }
    public int? BusinessId { get; set; }
    public ReportReason Reason { get; set; }
    public string? Details { get; set; }
    public ReportStatus Status { get; set; }
    public ReportResolution Resolution { get; set; }
    public int? ResolvedById { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public virtual User Reporter { get; set; } = null!;
    public virtual User? ResolvedBy { get; set; }
}
