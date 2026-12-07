using Intercon.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace Intercon.Domain.Entities;

public class User : IdentityUser<int>
{
    public User()
    {
        CreatedDate = UpdatedDate = DateTime.UtcNow;
    }

    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
#pragma warning disable CS8765 // Nullability of type of parameter doesn't match overridden member (possibly because of nullability attributes).
    public override string Email { get; set; } = null!;
#pragma warning restore CS8765 // Nullability of type of parameter doesn't match overridden member (possibly because of nullability attributes).
    public Role Role { get; set; }
    public bool IsBanned { get; set; }
    public DateTime? BannedAt { get; set; }
    public string? BanReason { get; set; }
    public bool IsTimedOut { get; set; }
    public DateTime? TimeoutUntil { get; set; }
    public string? TimeoutReason { get; set; }
    public DateTime? TimeoutAt { get; set; }

    public int? AvatarId { get; set; }

    public FileData? Avatar { get; set; } = null;
    public virtual ICollection<Business> Businesses { get; set; } = new List<Business>();
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public virtual ICollection<ReviewLike> ReviewLikes { get; set; } = new List<ReviewLike>();
    public virtual ICollection<CommentLike> CommentLikes { get; set; } = new List<CommentLike>();

    public DateTime CreatedDate { get; set; }
    public DateTime UpdatedDate { get; set; }
    public bool WasEdited => UpdatedDate != CreatedDate;
}
