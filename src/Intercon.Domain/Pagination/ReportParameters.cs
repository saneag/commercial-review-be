using Intercon.Domain.Enums;

namespace Intercon.Domain.Pagination;

public class ReportParameters : QueryStringParameters
{
    public ReportStatus? Status { get; set; }
    public ReportTargetType? TargetType { get; set; }
}

public class AdminUserParameters : QueryStringParameters
{
    public string? Search { get; set; }
    public Role? Role { get; set; }
    public bool? IsBanned { get; set; }
}

public class UserBusinessParameters : QueryStringParameters;
