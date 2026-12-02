namespace Intercon.Presentation.Extensions;

public static class AuthPolicies
{
    public const string AtLeastBusinessman = nameof(AtLeastBusinessman);
    public const string CanCreateBusiness = nameof(CanCreateBusiness);
    public const string AdminOrAbove = nameof(AdminOrAbove);
    public const string SuperAdminOnly = nameof(SuperAdminOnly);
}
