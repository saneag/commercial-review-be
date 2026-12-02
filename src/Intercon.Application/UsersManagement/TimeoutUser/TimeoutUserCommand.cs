using FluentValidation;
using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.Exceptions;
using Intercon.Domain.Enums;
using ValidationException = Intercon.Application.CustomExceptions.ValidationException;

namespace Intercon.Application.UsersManagement.TimeoutUser;

public sealed record TimeoutUserCommand(int ActorId, Role ActorRole, int UserId, int? DurationHours, string? Reason) : ICommand;

internal sealed class TimeoutUserCommandHandler(IUserRepository userRepository) : ICommandHandler<TimeoutUserCommand>
{
    public async Task Handle(TimeoutUserCommand command, CancellationToken cancellationToken)
    {
        if (command.ActorId == command.UserId)
        {
            throw new ValidationException("userId", "You can not time out yourself");
        }

        var user = await userRepository.GetUserByIdAsync(command.UserId, cancellationToken)
                   ?? throw new NotFoundException("User");

        if (!ModerationRules.CanModerate(command.ActorRole, user.Role))
        {
            throw new ForbiddenException("You are not allowed to time out this user");
        }

        var until = command.DurationHours is { } hours ? DateTime.UtcNow.AddHours(hours) : (DateTime?)null;

        await userRepository.SetTimeoutAsync(user.Id, until, command.Reason!.Trim(), cancellationToken);
    }
}

public sealed class TimeoutUserCommandValidator : AbstractValidator<TimeoutUserCommand>
{
    public TimeoutUserCommandValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.DurationHours).Must(TimeoutDurations.IsAllowed).WithMessage(TimeoutDurations.InvalidMessage);
    }
}
