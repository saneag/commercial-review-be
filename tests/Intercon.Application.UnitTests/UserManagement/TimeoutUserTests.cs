using Intercon.Application.Abstractions;
using Intercon.Application.CustomExceptions;
using Intercon.Application.Exceptions;
using Intercon.Application.UsersManagement;
using Intercon.Application.UsersManagement.LiftTimeout;
using Intercon.Application.UsersManagement.TimeoutUser;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using NSubstitute;

namespace Intercon.Application.UnitTests.UserManagement;

public class TimeoutUserTests
{
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();

    private void ExistingUser(int id, Role role) =>
        _userRepository.GetUserByIdAsync(id, Arg.Any<CancellationToken>()).Returns(new User { Id = id, Role = role });

    [Fact]
    public async Task Admin_CanTimeOutViewer_WithExpiryFromDuration()
    {
        ExistingUser(5, Role.User);
        var before = DateTime.UtcNow;

        await new TimeoutUserCommandHandler(_userRepository)
            .Handle(new TimeoutUserCommand(1, Role.Admin, 5, 24, " spam "), CancellationToken.None);

        await _userRepository.Received(1).SetTimeoutAsync(
            5,
            Arg.Is<DateTime?>(d => d >= before.AddHours(24) && d <= DateTime.UtcNow.AddHours(24)),
            "spam",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NullDuration_MeansNoExpiry()
    {
        ExistingUser(5, Role.Businessman);

        await new TimeoutUserCommandHandler(_userRepository)
            .Handle(new TimeoutUserCommand(1, Role.Admin, 5, null, "abuse"), CancellationToken.None);

        await _userRepository.Received(1).SetTimeoutAsync(5, null, "abuse", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Admin_CannotTimeOutAdmin_AndNobodyCanTimeOutSelf()
    {
        ExistingUser(5, Role.Admin);
        var handler = new TimeoutUserCommandHandler(_userRepository);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new TimeoutUserCommand(1, Role.Admin, 5, 1, "x"), CancellationToken.None));
        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new TimeoutUserCommand(1, Role.SuperAdmin, 1, 1, "x"), CancellationToken.None));

        await _userRepository.DidNotReceiveWithAnyArgs().SetTimeoutAsync(default, default, default!, default);
    }

    [Theory]
    [InlineData(1, "ok", true)]
    [InlineData(24, "ok", true)]
    [InlineData(168, "ok", true)]
    [InlineData(720, "ok", true)]
    [InlineData(null, "ok", true)]
    [InlineData(2, "ok", false)]
    [InlineData(0, "ok", false)]
    [InlineData(24, "", false)]
    [InlineData(24, null, false)]
    public void Validator_ChecksDurationAndReason(int? hours, string? reason, bool valid)
    {
        var result = new TimeoutUserCommandValidator().Validate(new TimeoutUserCommand(1, Role.Admin, 5, hours, reason));

        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public void Validator_RejectsReasonOver500()
    {
        var result = new TimeoutUserCommandValidator()
            .Validate(new TimeoutUserCommand(1, Role.Admin, 5, 1, new string('a', 501)));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task LiftTimeout_FollowsModerationRules()
    {
        ExistingUser(5, Role.User);
        ExistingUser(6, Role.Admin);
        var handler = new LiftTimeoutCommandHandler(_userRepository);

        await handler.Handle(new LiftTimeoutCommand(1, Role.Admin, 5), CancellationToken.None);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(new LiftTimeoutCommand(1, Role.Admin, 6), CancellationToken.None));
        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new LiftTimeoutCommand(1, Role.SuperAdmin, 1), CancellationToken.None));

        await _userRepository.Received(1).ClearTimeoutAsync(5, Arg.Any<CancellationToken>());
        await _userRepository.DidNotReceive().ClearTimeoutAsync(6, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void ActiveTimeout_BoundaryAtExpiry()
    {
        var now = new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

        Assert.True(UserTimeouts.IsActive(true, now.AddTicks(1), now));
        Assert.False(UserTimeouts.IsActive(true, now, now));
        Assert.True(UserTimeouts.IsActive(true, null, now));
        Assert.False(UserTimeouts.IsActive(false, now.AddHours(1), now));
    }

    [Fact]
    public void ToDto_NullWhenInactive_AndUtcWhenActive()
    {
        var now = DateTime.UtcNow;
        var until = DateTime.SpecifyKind(now.AddHours(1), DateTimeKind.Unspecified);

        Assert.Null(UserTimeouts.ToDto(true, now.AddSeconds(-1), "r", now));
        var dto = UserTimeouts.ToDto(true, until, "r", now)!;
        Assert.Equal(DateTimeKind.Utc, dto.Until!.Value.Kind);
        Assert.Equal("r", dto.Reason);
        Assert.Null(UserTimeouts.ToDto(true, null, "r", now)!.Until);
    }
}
