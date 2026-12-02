using Intercon.Domain.Enums;

namespace Intercon.Application.UsersManagement;

internal static class ModerationRules
{
    // Admins can only moderate viewers and businessmen; super admins can moderate anyone.
    public static bool CanModerate(Role actor, Role target) =>
        actor == Role.SuperAdmin
        || (actor == Role.Admin && target is Role.User or Role.Businessman);
}
