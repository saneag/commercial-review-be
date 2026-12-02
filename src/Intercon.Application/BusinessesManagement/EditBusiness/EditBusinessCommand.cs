using Intercon.Application.Abstractions;
using Intercon.Application.Abstractions.Messaging;
using Intercon.Application.CustomExceptions;
using Intercon.Application.BusinessesManagement.DeleteBusinessGalleryPhoto;
using Intercon.Application.DataTransferObjects;
using Intercon.Application.DataTransferObjects.Business;
using Intercon.Application.DataTransferObjects.Files;
using Intercon.Application.Exceptions;
using Intercon.Application.FilesManagement.DeleteFile;
using Intercon.Application.FilesManagement.UploadBusinessGalleryPhotos;
using Intercon.Application.FilesManagement.UploadFile;
using Intercon.Domain.Entities;
using MediatR;

namespace Intercon.Application.BusinessesManagement.EditBusiness;

public sealed record EditBusinessCommand(
        int CurrentUserId, 
        int BusinessId, 
        EditBusinessRequest Data, 
        bool IsAdmin = false) 
    : ICommand<BusinessDetailsDto?>;

public sealed class EditBusinessCommandHandler(
    IBusinessRepository businessRepository,
    IMediator mediator) : ICommandHandler<EditBusinessCommand, BusinessDetailsDto?>
{
    public async Task<BusinessDetailsDto?> Handle(EditBusinessCommand command, CancellationToken cancellationToken)
    {
        var existing = await businessRepository.GetBusinessByIdAsync(command.BusinessId, cancellationToken)
                       ?? throw new NotFoundException("Business");

        if (!command.IsAdmin && existing.OwnerId != command.CurrentUserId)
        {
            throw new ForbiddenException("You are not the owner of this business");
        }

        int? newLogoId = null;
        int? oldLogoId = null;
        if (command.Data.Logo is not null)
        {
            var logo = await mediator.Send(new UploadFileCommand(command.Data.Logo), cancellationToken)
                       ?? throw new ValidationException("logo", "Can not upload image file");

            newLogoId = logo.Id;
            oldLogoId = await businessRepository.GetBusinessLogoIdAsync(command.BusinessId, cancellationToken);
        }

        Business? business;
        try
        {
            if (command.Data.PhotosToDelete is not null && command.Data.PhotosToDelete.Length != 0)
            {
                foreach (var photoId in command.Data.PhotosToDelete)
                {
                    await mediator.Send(new DeleteBusinessGalleryPhotoCommand(command.BusinessId, command.CurrentUserId, photoId, command.IsAdmin), cancellationToken);
                }
            }

            if (command.Data.GalleryPhotos is not null && command.Data.GalleryPhotos.Any())
            {
                await mediator.Send(new UploadBusinessGalleryPhotosCommand(
                        command.Data.GalleryPhotos, command.BusinessId),
                    cancellationToken);
            }

            business = await businessRepository.UpdateBusinessAsync(
                command.BusinessId,
                command.Data,
                newLogoId,
                cancellationToken);
        }
        catch when (newLogoId is not null)
        {
            await mediator.Send(new DeleteFileCommand(newLogoId.Value), CancellationToken.None);
            throw;
        }

        if (business is null)
        {
            if (newLogoId is not null)
                await mediator.Send(new DeleteFileCommand(newLogoId.Value), cancellationToken);

            return null;
        }

        // The previous logo is only removed once the new one is saved.
        if (newLogoId is not null && oldLogoId is not null)
            await mediator.Send(new DeleteFileCommand(oldLogoId.Value), cancellationToken);

        return new BusinessDetailsDto(
            business.Id,
            business.OwnerId,
            business.Title,
            business.ShortDescription,
            business.FullDescription,
            business.Rating,
            business.LogoId is not null ? business.Logo?.Path : null,
            business.GalleryPhotos.Select(photo => new BusinessGalleryPhotoDto { Id = photo.Id, Path = photo.Path }),
            business.Address,
            business.ReviewsCount,
            (int)business.Category,
            (int)business.Status);
    }
}