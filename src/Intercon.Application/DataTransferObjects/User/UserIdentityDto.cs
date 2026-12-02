namespace Intercon.Application.DataTransferObjects.User;

public record UserIdentityDto(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    string? AvatarPath,
    int Role,
    TimeoutDto? Timeout = null);
