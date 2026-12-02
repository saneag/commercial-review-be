using FluentValidation.TestHelper;
using Intercon.Application.Abstractions;
using Intercon.Application.DataTransferObjects.User;
using Intercon.Application.UsersManagement.RegisterUser;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using MediatR;
using NSubstitute;

namespace Intercon.Application.UnitTests.UserManagement;

public class RegisterUserTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();

    private static RegisterUserCommand CommandWith(AccountType accountType) => new(new RegisterUserDto
    {
        FirstName = "Jane",
        LastName = "Doe",
        Email = "jane@mock.test",
        Password = "password1",
        AccountType = accountType
    });

    [Theory]
    [InlineData(AccountType.Viewer)]
    [InlineData(AccountType.Businessman)]
    public async Task Validator_AcceptsKnownAccountTypes(AccountType accountType)
    {
        var validator = new RegisterUserCommandValidator(_userRepository);

        var result = await validator.TestValidateAsync(CommandWith(accountType));

        result.ShouldNotHaveValidationErrorFor(x => x.Data.AccountType);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(-1)]
    public async Task Validator_RejectsRoleEscalation(int accountType)
    {
        var validator = new RegisterUserCommandValidator(_userRepository);

        var result = await validator.TestValidateAsync(CommandWith((AccountType)accountType));

        result.ShouldHaveValidationErrorFor(x => x.Data.AccountType);
    }

    [Theory]
    [InlineData(AccountType.Viewer, Role.User)]
    [InlineData(AccountType.Businessman, Role.Businessman)]
    public async Task Handler_MapsAccountTypeToRole(AccountType accountType, Role expected)
    {
        _userRepository.CreateUserAsync(Arg.Any<User>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        var handler = new RegisterUserCommandHandler(Substitute.For<IMediator>(), _userRepository);

        await handler.Handle(CommandWith(accountType), CancellationToken.None);

        await _userRepository.Received(1).CreateUserAsync(
            Arg.Is<User>(u => u.Role == expected), "password1", Arg.Any<CancellationToken>());
    }
}
