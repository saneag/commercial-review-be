using FluentValidation.TestHelper;
using Intercon.Application.Abstractions;
using Intercon.Application.DataTransferObjects.User;
using Intercon.Application.UsersManagement.ChangePassword;
using Intercon.Application.UsersManagement.EditUser;
using Intercon.Domain.Entities;
using Intercon.Domain.Identity;
using MediatR;
using NSubstitute;

namespace Intercon.Application.UnitTests.UserManagement;

public class ChangePasswordTests
{
    private readonly ChangePasswordCommandValidator _validator = new();

    private static ChangePasswordCommand Command(
        string current = "old-password", string next = "new-password", string? confirm = null) =>
        new(1, new ChangePasswordRequest
        {
            CurrentPassword = current,
            NewPassword = next,
            ConfirmPassword = confirm ?? next
        });

    [Fact]
    public void Validator_AcceptsValidRequest() =>
        _validator.TestValidate(Command()).ShouldNotHaveAnyValidationErrors();

    [Fact]
    public void Validator_RejectsMissingCurrentPassword() =>
        _validator.TestValidate(Command(current: ""))
            .ShouldHaveValidationErrorFor(x => x.Data.CurrentPassword);

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    public void Validator_RejectsWeakNewPassword(string next) =>
        _validator.TestValidate(Command(next: next))
            .ShouldHaveValidationErrorFor(x => x.Data.NewPassword);

    [Fact]
    public void Validator_RejectsMismatchedConfirmation() =>
        _validator.TestValidate(Command(confirm: "different-password"))
            .ShouldHaveValidationErrorFor(x => x.Data.ConfirmPassword);

    [Fact]
    public void Validator_RejectsNewPasswordEqualToCurrent() =>
        _validator.TestValidate(Command(current: "same-password", next: "same-password"))
            .ShouldHaveValidationErrorFor(x => x.Data.NewPassword);

    [Fact]
    public async Task Handler_DelegatesToIdentityServiceAndReturnsItsTokens()
    {
        var identityService = Substitute.For<IIdentityService>();
        var tokens = new Tokens { AccessToken = "a", RefreshToken = "r" };
        identityService.ChangePasswordAsync(1, "old-password", "new-password", Arg.Any<CancellationToken>())
            .Returns(tokens);
        var handler = new ChangePasswordCommandHandler(identityService);

        var result = await handler.Handle(Command(), CancellationToken.None);

        Assert.Same(tokens, result);
    }

    [Fact]
    public async Task EditUser_NeverForwardsAnEmail()
    {
        Assert.Null(typeof(EditUserDto).GetProperty("Email"));
        Assert.Null(typeof(EditUser).GetProperty("Email"));

        var userRepository = Substitute.For<IUserRepository>();
        userRepository.UpdateUserAsync(Arg.Any<EditUser>(), Arg.Any<CancellationToken>())
            .Returns(new User { Id = 1, Email = "kept@mock.test", FirstName = "A", LastName = "B" });
        var handler = new EditUserCommandHandler(userRepository, Substitute.For<IMediator>());

        var result = await handler.Handle(
            new EditUserCommand(1, new EditUserDto { FirstName = "A" }, null), CancellationToken.None);

        Assert.Equal("kept@mock.test", result.Email);
    }
}
