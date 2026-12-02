using Intercon.Application.DataTransferObjects.User;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.UsersManagement.ChangePassword;
using Intercon.Application.UsersManagement.ForgotPassword;
using Intercon.Application.UsersManagement.GetUser;
using Intercon.Application.UsersManagement.GetUserTimeout;
using Intercon.Application.UsersManagement.Logout;
using Intercon.Application.UsersManagement.RefreshToken;
using System.IdentityModel.Tokens.Jwt;
using Intercon.Domain.Enums;
using Intercon.Application.UsersManagement.ResetPassword;
using Intercon.Application.UsersManagement.VerifyPasswordResetCode;
using Intercon.Domain.Identity;
using Intercon.Presentation.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Intercon.Application.CustomExceptions;
using Intercon.Application.UsersManagement.LoginUser;
using Intercon.Application.UsersManagement.RegisterUser;
using ResetPasswordRequest = Intercon.Application.DataTransferObjects.User.ResetPasswordRequest;

namespace Intercon.Presentation.Controllers;

[Route("api/users")]
[ApiController]
public class IdentityController(IMediator mediator) : BaseController
{
    [HttpPost("login")]
    [EnableRateLimiting(RateLimiting.StrictPolicy)]
    [ProducesResponseType(typeof(UserIdentityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ExceptionDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> LoginUser([FromBody] LoginUserDto userToLogin, CancellationToken cancellationToken)
    {
        var tokens = await mediator.Send(new LoginUserCommand(userToLogin), cancellationToken);

        AuthCookies.Append(HttpContext, tokens);

        return Ok(await GetIdentityAsync(tokens.AccessToken, cancellationToken));
    }

    [HttpPost("register")]
    [EnableRateLimiting(RateLimiting.StrictPolicy)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ExceptionDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterUser([FromBody] RegisterUserDto userToAdd, CancellationToken cancellationToken)
    {
        await mediator.Send(new RegisterUserCommand(userToAdd), cancellationToken);

        return Ok();
    }

    [AllowAnonymous]
    [HttpPost("refresh-token")]
    [EnableRateLimiting(RateLimiting.RefreshPolicy)]
    [ProducesResponseType(typeof(UserIdentityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(AuthCookies.RefreshToken, out var refreshToken)
            || string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized();
        }

        Tokens tokens;
        try
        {
            tokens = await mediator.Send(new RefreshTokenCommand(refreshToken), cancellationToken);
        }
        catch (InvalidOperationException)
        {
            // Cookies are left alone: a concurrent refresh may have just set fresh ones.
            return Unauthorized();
        }

        AuthCookies.Append(HttpContext, tokens);

        return Ok(await GetIdentityAsync(tokens.AccessToken, cancellationToken));
    }

    [Authorize]
    [HttpGet("identity")]
    [ProducesResponseType(typeof(UserIdentityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetUserIdentity(CancellationToken cancellationToken)
    {
        var currentUserId = HttpContext.User.GetUserId();

        var user = await mediator.Send(new GetUserQuery(currentUserId), cancellationToken);

        return user is null
            ? Unauthorized()
            : Ok(ToIdentity(
                user,
                (int)HttpContext.User.GetUserRole(),
                await mediator.Send(new GetUserTimeoutQuery(currentUserId), cancellationToken)));
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimiting.StrictPolicy)]
    [ProducesResponseType(typeof(GenericMessage), StatusCodes.Status200OK)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest forgotPasswordDto,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new ForgotPasswordCommand(forgotPasswordDto.Email), cancellationToken);

        return Ok(new GenericMessage("If the email is registered, a reset code has been sent."));
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimiting.StrictPolicy)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest resetPasswordRequest,
        CancellationToken cancellationToken)
    {
        await mediator.Send(new ResetPasswordCommand(resetPasswordRequest), cancellationToken);

        return Ok();
    }

    [Authorize]
    [HttpPost("change-password")]
    [EnableRateLimiting(RateLimiting.StrictPolicy)]
    [ProducesResponseType(typeof(GenericMessage), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ExceptionDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var tokens = await mediator.Send(
            new ChangePasswordCommand(HttpContext.User.GetUserId(), request), cancellationToken);

        AuthCookies.Append(HttpContext, tokens);

        return Ok(new GenericMessage("Password updated."));
    }

    [HttpGet("verify-reset-code")]
    [EnableRateLimiting(RateLimiting.StrictPolicy)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyResetCode([FromQuery] string email, [FromQuery] string code,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new VerifyPasswordResetCodeQuery(email, code), cancellationToken);

        return result ? Ok() : BadRequest();
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        if (HttpContext.User.Identity?.IsAuthenticated == true)
        {
            await mediator.Send(new LogoutCommand(HttpContext.User.GetUserId()), CancellationToken.None);
        }
        else if (Request.Cookies.TryGetValue(AuthCookies.RefreshToken, out var refreshToken)
                 && !string.IsNullOrEmpty(refreshToken))
        {
            await mediator.Send(new LogoutByRefreshTokenCommand(refreshToken), CancellationToken.None);
        }

        AuthCookies.Clear(HttpContext);

        return Ok();
    }

    private async Task<UserIdentityDto?> GetIdentityAsync(string accessToken, CancellationToken cancellationToken)
    {
        var claims = new JwtSecurityTokenHandler().ReadJwtToken(accessToken).Claims;
        var userId = int.Parse(claims.First(x => x.Type == JwtClaimType.UserId).Value);
        var role = int.Parse(claims.First(x => x.Type == JwtClaimType.Role).Value);

        var user = await mediator.Send(new GetUserQuery(userId), cancellationToken);

        return user is null
            ? null
            : ToIdentity(user, role, await mediator.Send(new GetUserTimeoutQuery(userId), cancellationToken));
    }

    private static UserIdentityDto ToIdentity(UserDetailsDto user, int role, TimeoutDto? timeout) =>
        new(user.Id, user.FirstName, user.LastName, user.Email, user.AvatarPath, role, timeout);
}

public sealed record GenericMessage(string Message);
