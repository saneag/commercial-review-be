using FluentValidation;
using Intercon.Application.Abstractions;
using Intercon.Application.FilesManagement;

namespace Intercon.Application.BusinessesManagement.EditBusiness;

public class EditBusinessCommandValidator : AbstractValidator<EditBusinessCommand>
{
    public EditBusinessCommandValidator(IBusinessRepository businessRepository, IImageValidator imageValidator)
    {
        RuleFor(x => x.BusinessId)
            .NotEmpty()
            .MustAsync(businessRepository.BusinessExistsAsync)
            .WithMessage("Business not found");

        RuleFor(x => new { x.BusinessId, x.CurrentUserId })
            .MustAsync(async (data, ctx) =>
                await businessRepository.UserOwnsBusinessAsync(data.CurrentUserId, data.BusinessId, ctx))
            .WithMessage("Current user is not the owner of this business");

        When(x => !string.IsNullOrEmpty(x.Data.Title), () =>
        {
            RuleFor(x => x.Data.Title)
                .MaximumLength(255)
                .WithName(x => nameof(x.Data.Title));
        });
        When(x => !string.IsNullOrEmpty(x.Data.ShortDescription), () =>
        {
            RuleFor(x => x.Data.ShortDescription)
                .MaximumLength(500)
                .WithName(x => nameof(x.Data.ShortDescription));
        });
        When(x => !string.IsNullOrEmpty(x.Data.FullDescription), () =>
        {
            RuleFor(x => x.Data.FullDescription)
                .MaximumLength(20000)
                .WithName(x => nameof(x.Data.FullDescription));
        });
        When(x => x.Data.Address != null, () =>
        {
            RuleFor(x => x.Data.Address!.Street)
                .MaximumLength(255)
                .WithName(x => nameof(x.Data.Address.Street));

            RuleFor(x => x.Data.Address!.Latitude)
                .MaximumLength(255)
                .WithName(x => nameof(x.Data.Address.Latitude));

            RuleFor(x => x.Data.Address!.Longitude)
                .MaximumLength(255)
                .WithName(x => nameof(x.Data.Address.Longitude));
        });

        this.RuleForGalleryPhotos(x => x.Data.GalleryPhotos, imageValidator);
    }
}
