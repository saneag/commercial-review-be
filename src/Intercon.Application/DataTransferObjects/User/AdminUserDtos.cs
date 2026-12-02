namespace Intercon.Application.DataTransferObjects.User;

public record AdminUserDto(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    int Role,
    bool IsBanned,
    string? BanReason,
    DateTime CreatedDate);

public record ChangeUserRoleRequest(int Role);

public record BanUserRequest(string Reason);
