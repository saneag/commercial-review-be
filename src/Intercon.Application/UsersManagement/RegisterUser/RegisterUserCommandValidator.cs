using FluentValidation;
using Intercon.Application.Abstractions;

namespace Intercon.Application.UsersManagement.RegisterUser;

public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
{
    public RegisterUserCommandValidator(IUserRepository userRepository)
    {
        RuleFor(x => x.Data.FirstName)
            .NotEmpty()
            .MaximumLength(50)
            .WithName(x => nameof(x.Data.FirstName));
        RuleFor(x => x.Data.LastName)
            .MaximumLength(50)
            .WithName(x => nameof(x.Data.LastName));
        RuleFor(x => x.Data.Email)
            .NotEmpty()
            .EmailAddress()
            .WithName(x => nameof(x.Data.Email));
        RuleFor(x => x.Data.Password)
            .NotEmpty()
            .Length(8, 50)
            .WithName(x => nameof(x.Data.Password));

        RuleFor(x => x.Data.AccountType)
            .IsInEnum()
            .WithName(x => nameof(x.Data.AccountType));

        RuleFor(x => x.Data.Email)
            .MustAsync(async (s, token) => !await userRepository.UserEmailExistsAsync(s, token))
            .WithMessage("The email must be unique");
    }
}
