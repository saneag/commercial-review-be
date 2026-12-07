using Intercon.Domain.Enums;
using System.Security.Claims;

namespace Intercon.Presentation.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal claimsPrincipal)
    {
        var authenticatedUserIdClaim = claimsPrincipal.FindFirstValue(JwtClaimType.UserId);

        if (authenticatedUserIdClaim is null)
        {
            throw new InvalidOperationException("User is not authenticated");
        }

        return int.Parse(authenticatedUserIdClaim);
    }
    public static int? GetUserIdIfExists(this ClaimsPrincipal claimsPrincipal)
    {
        var authenticatedUserIdClaim = claimsPrincipal.FindFirstValue(JwtClaimType.UserId);

        if (authenticatedUserIdClaim is null)
        {
            return null;
        }

        return int.Parse(authenticatedUserIdClaim);
    }
    public static bool IsAdminOrSuperAdmin(this ClaimsPrincipal claimsPrincipal)
    {
        var userRoleClaim = claimsPrincipal.FindFirstValue(JwtClaimType.Role);

        return userRoleClaim is not null
               && int.TryParse(userRoleClaim, out var role)
               && (role == (int)Role.Admin || role == (int)Role.SuperAdmin);
    }

    public static Role GetUserRole(this ClaimsPrincipal claimsPrincipal)
    {
        var userRoleClaim = claimsPrincipal.FindFirstValue(JwtClaimType.Role);

        if (userRoleClaim is null)
        {
            throw new InvalidOperationException("User role not found");
        }

        return (Role)int.Parse(userRoleClaim);
    }
}
