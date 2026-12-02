using FluentValidation;
using Intercon.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace Intercon.Application.FilesManagement;

public static class ImageRuleBuilderExtensions
{
    public static void RuleForGalleryPhotos<T>(
        this AbstractValidator<T> validator,
        Func<T, IEnumerable<IFormFile>?> selector,
        IImageValidator imageValidator) =>
        validator.RuleForEach(x => selector(x)!)
            .Where(file => file.Length > 0)
            .MustBeValidImage(imageValidator)
            .When(x => selector(x) is not null)
            .OverridePropertyName("GalleryPhotos");

    public static IRuleBuilderOptions<T, IFormFile> MustBeValidImage<T>(
        this IRuleBuilder<T, IFormFile> ruleBuilder,
        IImageValidator imageValidator) =>
        ruleBuilder
            .MustAsync((file, cancellationToken) => imageValidator.IsValidImageAsync(file, cancellationToken))
            .WithMessage("Bad file type or size: use a JPG, PNG or WebP image of at most 5 MB");
}
