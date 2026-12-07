using FluentValidation;
using Intercon.Application.Abstractions;
using Intercon.Application.FilesManagement;

namespace Intercon.Application.BusinessesManagement.CreateBusiness;

public class CreateBusinessCommandValidator : AbstractValidator<CreateBusinessCommand>
{
    public CreateBusinessCommandValidator(
        IBusinessRepository businessRepository,
        IUserRepository userRepository,
        IImageValidator imageValidator)
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .DependentRules(() =>
            {
                RuleFor(x => x.UserId)
                    .MustAsync(userRepository.UserExistsAsync)
                    .WithMessage("The user doesn't exists");
            });

        RuleFor(x => x.Data.Title)
            .NotEmpty()
            .MaximumLength(255)
            .WithName(x => nameof(x.Data.Title));

        RuleFor(x => x.Data.ShortDescription)
            .NotEmpty()
            .MaximumLength(500)
            .WithName(x => nameof(x.Data.ShortDescription));

        RuleFor(x => x.Data.FullDescription)
            .MaximumLength(20000)
            .WithName(x => nameof(x.Data.FullDescription));

        When(x => x.Data.Address != null, () =>
        {
            RuleFor(x => x.Data.Address.Street)
                .MaximumLength(300)
                .WithName(x => nameof(x.Data.Address.Street));
        });

        this.RuleForGalleryPhotos(x => x.Data.GalleryPhotos, imageValidator);
    }
}
