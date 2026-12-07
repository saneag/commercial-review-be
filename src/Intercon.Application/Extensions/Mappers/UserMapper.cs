using Intercon.Application.DataTransferObjects.User;
using Intercon.Domain.Entities;

namespace Intercon.Application.Extensions.Mappers;

public static class UserMapper
{
    public static User ToEntity(this UserDto user)
    {
        return new User
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            //Password = user.Password,
        };
    }

    public static UserDto ToDto(this User user)
    {
        return new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email!,
            //Password = user.Password,
        };
    }

    public static User ToEntity(this RegisterUserDto user)
    {
        return new User
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            UserName = user.Email
        };
    }

    public static UserPublicDetailsDto ToUserPublicDetailsDto(this User user)
    {
        return new UserPublicDetailsDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            AvatarPath = user.Avatar?.Path
        };
    }

    public static UserDetailsDto ToUserDetailsDto(this User user)
    {
        return new UserDetailsDto(
            user.Id,
            user.FirstName,
            user.LastName,
            user.Email!,
            user.Avatar?.Path
        );
    }
}
