using FluentValidation.TestHelper;
using Intercon.Application.Abstractions;
using Intercon.Application.FilesManagement.UploadBusinessGalleryPhotos;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace Intercon.Application.UnitTests.FilesManagement;

public class UploadBusinessGalleryPhotosValidatorTests
{
    private static IFormFile File(string name, int length)
    {
        var file = Substitute.For<IFormFile>();
        file.FileName.Returns(name);
        file.Length.Returns(length);

        return file;
    }

    [Fact]
    public async Task Validator_RunsTheSharedImageValidator_ForEveryNonEmptyPhoto()
    {
        var imageValidator = Substitute.For<IImageValidator>();
        var good = File("good.png", 10);
        var bad = File("bad.png", 10);
        imageValidator.IsValidImageAsync(good, Arg.Any<CancellationToken>()).Returns(true);
        imageValidator.IsValidImageAsync(bad, Arg.Any<CancellationToken>()).Returns(false);
        var validator = new UploadBusinessGalleryPhotosCommandValidator(imageValidator);

        var result = await validator.TestValidateAsync(
            new UploadBusinessGalleryPhotosCommand([good, bad, File("empty.png", 0)], 1));

        Assert.Single(result.Errors);
        await imageValidator.Received(2).IsValidImageAsync(Arg.Any<IFormFile>(), Arg.Any<CancellationToken>());
    }
}
