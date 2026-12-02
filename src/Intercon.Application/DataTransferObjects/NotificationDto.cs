using Intercon.Domain.Enums;

namespace Intercon.Application.DataTransferObjects;

public record NotificationDto(
    int Id,
    NotificationType Type,
    bool IsRead,
    DateTime CreatedDate,
    string? ActorName,
    int? BusinessId,
    string? BusinessTitle,
    int? ReviewAuthorId,
    int? CommentId,
    string? Message);
