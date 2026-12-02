namespace Intercon.Application.DataTransferObjects.Comment;

public record UserCommentDto
{
    public int Id { get; init; }
    public string Text { get; init; } = string.Empty;
    public int LikesCount { get; init; }

    public int BusinessId { get; init; }
    public string BusinessTitle { get; init; } = string.Empty;
    public string? BusinessLogoPath { get; init; }
    public int ReviewAuthorId { get; init; }

    public DateTime CreatedDate { get; init; }
    public DateTime UpdatedDate { get; init; }
    public bool WasEdited => UpdatedDate != CreatedDate;
}
