using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Intercon.Application.UsersManagement.VerifyPasswordResetCode;

public sealed record VerifyPasswordResetCodeQuery(string Email, string PasswordResetCode) : IQuery<bool>;

internal sealed class VerifyPasswordResetCodeQueryHandler(
    UserManager<User> userManager,
    IIdentityService identityService)
    : IQueryHandler<VerifyPasswordResetCodeQuery, bool>
{
    public async Task<bool> Handle(VerifyPasswordResetCodeQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.Email) || string.IsNullOrWhiteSpace(query.PasswordResetCode))
        {
            return false;
        }

        var user = await userManager.FindByEmailAsync(query.Email);

        return user is not null
               && await identityService.VerifyResetPasswordCode(user.Id, query.PasswordResetCode, consume: false);
    }
}
