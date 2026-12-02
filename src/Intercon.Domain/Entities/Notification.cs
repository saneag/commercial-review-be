using Intercon.Domain.Abstractions;
using Intercon.Domain.Enums;

namespace Intercon.Domain.Entities;

public class Notification : Entity, IEntity
{
    public int Id { get; init; }
    public int UserId { get; set; }
    public NotificationType Type { get; set; }
    public int? ActorId { get; set; }

    public int? BusinessId { get; set; }
    public string? BusinessTitle { get; set; }
    public int? ReviewAuthorId { get; set; }
    public int? CommentId { get; set; }

    public string? Message { get; set; }
    public bool IsRead { get; set; }

    public virtual User User { get; set; } = null!;
    public virtual User? Actor { get; set; }
}
