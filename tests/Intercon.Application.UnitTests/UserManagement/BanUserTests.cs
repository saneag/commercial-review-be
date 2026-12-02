using Intercon.Application.Abstractions;
using Intercon.Application.CustomExceptions;
using Intercon.Application.Exceptions;
using Intercon.Application.UsersManagement.BanUser;
using Intercon.Application.UsersManagement.ChangeUserRole;
using Intercon.Application.UsersManagement.UnbanUser;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using NSubstitute;

namespace Intercon.Application.UnitTests.UserManagement;

public class BanUserTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly IIdentityService _identityService = Substitute.For<IIdentityService>();

    private void ExistingUser(int id, Role role) =>
        _userRepository.GetUserByIdAsync(id, Arg.Any<CancellationToken>()).Returns(new User { Id = id, Role = role });

    [Theory]
    [InlineData(Role.User)]
    [InlineData(Role.Businessman)]
    public async Task Admin_CanBanViewersAndBusinessmen_AndTokensAreRevoked(Role target)
    {
        ExistingUser(5, target);
        var handler = new BanUserCommandHandler(_userRepository, _identityService);

        await handler.Handle(new BanUserCommand(1, Role.Admin, 5, "spam"), CancellationToken.None);

        await _userRepository.Received(1).SetBanAsync(5, true, "spam", Arg.Any<CancellationToken>());
        await _identityService.Received(1).LogoutUserAsync(5, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(Role.Admin)]
    [InlineData(Role.SuperAdmin)]
    public async Task Admin_CannotBanAdmins(Role target)
    {
        ExistingUser(5, target);
        var handler = new BanUserCommandHandler(_userRepository, _identityService);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new BanUserCommand(1, Role.Admin, 5, "spam"), CancellationToken.None));

        await _userRepository.DidNotReceiveWithAnyArgs().SetBanAsync(default, default, default, default);
    }

    [Fact]
    public async Task SuperAdmin_CanBanAdmin_ButNotSelf()
    {
        ExistingUser(5, Role.Admin);
        var handler = new BanUserCommandHandler(_userRepository, _identityService);

        await handler.Handle(new BanUserCommand(1, Role.SuperAdmin, 5, "abuse"), CancellationToken.None);
        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new BanUserCommand(1, Role.SuperAdmin, 1, "abuse"), CancellationToken.None));

        await _userRepository.Received(1).SetBanAsync(5, true, "abuse", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Admin_CannotUnbanAdmin()
    {
        ExistingUser(5, Role.Admin);
        var handler = new UnbanUserCommandHandler(_userRepository);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new UnbanUserCommand(Role.Admin, 5), CancellationToken.None));
    }

    [Fact]
    public async Task ChangeRole_RejectsSelfAndUnknownRole()
    {
        _userRepository.UserExistsAsync(5, Arg.Any<CancellationToken>()).Returns(true);
        var handler = new ChangeUserRoleCommandHandler(_userRepository);

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new ChangeUserRoleCommand(1, 1, (int)Role.Admin), CancellationToken.None));
        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new ChangeUserRoleCommand(1, 5, 9), CancellationToken.None));

        await handler.Handle(new ChangeUserRoleCommand(1, 5, (int)Role.Businessman), CancellationToken.None);
        await _userRepository.Received(1).SetRoleAsync(5, Role.Businessman, Arg.Any<CancellationToken>());
    }
}
