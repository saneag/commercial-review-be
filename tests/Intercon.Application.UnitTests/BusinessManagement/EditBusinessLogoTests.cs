using Intercon.Application.Abstractions;
using Intercon.Application.BusinessesManagement.EditBusiness;
using Intercon.Application.DataTransferObjects.Business;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.Exceptions;
using Intercon.Application.FilesManagement.DeleteFile;
using Intercon.Application.FilesManagement.UploadFile;
using Intercon.Domain.ComplexTypes;
using Intercon.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace Intercon.Application.UnitTests.BusinessManagement;

public class EditBusinessLogoTests
{
    private const int OldLogoId = 40;
    private const int NewLogoId = 50;

    private readonly IBusinessRepository _businesses = Substitute.For<IBusinessRepository>();
    private readonly IMediator _mediator = Substitute.For<IMediator>();
    private readonly EditBusinessCommandHandler _handler;
    private readonly EditBusinessRequest _data =
        new(null, null, null, null, null, Substitute.For<IFormFile>(), null, null);

    public EditBusinessLogoTests()
    {
        _handler = new EditBusinessCommandHandler(_businesses, _mediator);
        _businesses.GetBusinessByIdAsync(3, Arg.Any<CancellationToken>()).Returns(new Business { Id = 3, OwnerId = 7 });
        _businesses.GetBusinessLogoIdAsync(3, Arg.Any<CancellationToken>()).Returns(OldLogoId);
        _businesses.UpdateBusinessAsync(3, _data, NewLogoId, Arg.Any<CancellationToken>())
            .Returns(new Business { Id = 3, OwnerId = 7, Address = new Address() });
        _mediator.Send(Arg.Any<UploadFileCommand>(), Arg.Any<CancellationToken>())
            .Returns(new FileDataDto(NewLogoId, "/uploads/new.png"));
    }

    private Task UploadedFile() => _mediator.DidNotReceive().Send(Arg.Any<UploadFileCommand>(), Arg.Any<CancellationToken>());

    [Fact]
    public async Task ForbiddenEdit_UploadsNothing()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => _handler.Handle(new EditBusinessCommand(8, 3, _data), default));

        await UploadedFile();
    }

    [Fact]
    public async Task EditOfMissingBusiness_UploadsNothing()
    {
        _businesses.GetBusinessByIdAsync(99, Arg.Any<CancellationToken>()).Returns((Business?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _handler.Handle(new EditBusinessCommand(7, 99, _data), default));

        await UploadedFile();
    }

    [Fact]
    public async Task SuccessfulEdit_SavesNewLogoFirst_ThenRemovesTheOldOne()
    {
        await _handler.Handle(new EditBusinessCommand(7, 3, _data), default);

        Received.InOrder(() =>
        {
            _mediator.Send(Arg.Any<UploadFileCommand>(), Arg.Any<CancellationToken>());
            _businesses.UpdateBusinessAsync(3, _data, NewLogoId, Arg.Any<CancellationToken>());
            _mediator.Send(Arg.Is<DeleteFileCommand>(c => c.Id == OldLogoId), Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task FailedUpdate_RemovesTheNewLogo_AndKeepsTheOldOne()
    {
        _businesses.UpdateBusinessAsync(3, _data, NewLogoId, Arg.Any<CancellationToken>())
            .Returns<Business?>(_ => throw new InvalidOperationException("db down"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _handler.Handle(new EditBusinessCommand(7, 3, _data), default));

        await _mediator.Received(1).Send(Arg.Is<DeleteFileCommand>(c => c.Id == NewLogoId), Arg.Any<CancellationToken>());
        await _mediator.DidNotReceive().Send(Arg.Is<DeleteFileCommand>(c => c.Id == OldLogoId), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LogoThatCannotBeUploaded_IsAValidationError()
    {
        _mediator.Send(Arg.Any<UploadFileCommand>(), Arg.Any<CancellationToken>()).Returns((FileDataDto?)null);

        await Assert.ThrowsAsync<Intercon.Application.CustomExceptions.ValidationException>(
            () => _handler.Handle(new EditBusinessCommand(7, 3, _data), default));

        await _businesses.DidNotReceive().UpdateBusinessAsync(
            Arg.Any<int>(), Arg.Any<EditBusinessRequest>(), Arg.Any<int?>(), Arg.Any<CancellationToken>());
    }
}
