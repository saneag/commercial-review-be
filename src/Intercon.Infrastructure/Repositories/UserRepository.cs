using Intercon.Application.Abstractions;
using Intercon.Application.UsersManagement.EditUser;
using Intercon.Domain.Entities;
using Intercon.Domain.Enums;
using Intercon.Domain.Pagination;
using Intercon.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Intercon.Infrastructure.Repositories;

public class UserRepository(
    InterconDbContext context,
    UserManager<User> userManager) 
    : IUserRepository
{
    public async Task<User?> GetUserByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await userManager.Users
            .AsNoTracking()
            .Include(x => x.Avatar)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<User>> GetAllUsersAsync(CancellationToken cancellationToken)
    {
        var usersDb = await userManager.Users
            .Include(x => x.Avatar)
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken); //this operation is not efficient, but for now it's ok

        return usersDb;
    }

    public async Task<bool> CreateUserAsync(User newUser, string password, CancellationToken cancellationToken)
    {
        var date = DateTime.UtcNow;

        var result = await userManager.CreateAsync(
            new User
            {
                FirstName = newUser.FirstName,
                LastName = newUser.LastName,
                Email = newUser.Email,
                UserName = BuildUserName(newUser.Email!),
                Role = newUser.Role,
                CreatedDate = date,
                UpdatedDate = date,
            },
            password
        );

        return result.Succeeded;
    }

    // The username column is limited to 50 characters, so long emails fall back to a unique value.
    private static string BuildUserName(string email) =>
        email.Length <= 50 ? email : Guid.NewGuid().ToString("N");

    public async Task<User?> UpdateUserAsync(EditUser newUserData, CancellationToken cancellationToken)
    {
        var userDb = await userManager.Users
            .Include(x => x.Avatar)
            .FirstOrDefaultAsync(x => x.Id == newUserData.UserId, cancellationToken);

        if (userDb == null)
        {
            return null;
        }

        if (!string.IsNullOrEmpty(newUserData.FirstName))
        {
            userDb.FirstName = newUserData.FirstName;
        }
        if (!string.IsNullOrEmpty(newUserData.LastName))
        {
            userDb.LastName = newUserData.LastName;
        }
        if (!string.IsNullOrEmpty(newUserData.Email))
        {
            userDb.Email = newUserData.Email;
        }
        if (newUserData.AvatarId.HasValue)
        {
            userDb.AvatarId = newUserData.AvatarId.Value;
        }

        userDb.UpdatedDate = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);

        return userDb;
    }

    public async Task<bool> DeleteUserAsync(int id, CancellationToken cancellationToken)
    {
        var userDb = await userManager.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (userDb == null)
        {
            return false;
        }

        var rows = await userManager.Users
            .Where(x => x.Id == userDb.Id)
            .ExecuteDeleteAsync(cancellationToken);

        return rows != 0;
    }

    public async Task<PaginatedList<User>> GetPagedForAdminAsync(AdminUserParameters parameters, CancellationToken cancellationToken)
    {
        var users = context.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var search = parameters.Search.Trim().ToLower();
            users = users.Where(x =>
                x.FirstName.ToLower().Contains(search)
                || x.LastName.ToLower().Contains(search)
                || x.Email.ToLower().Contains(search)
                || (x.FirstName + " " + x.LastName).ToLower().Contains(search));
        }

        if (parameters.Role.HasValue)
        {
            users = users.Where(x => x.Role == parameters.Role.Value);
        }

        if (parameters.IsBanned.HasValue)
        {
            users = users.Where(x => x.IsBanned == parameters.IsBanned.Value);
        }

        return await PaginatedList<User>.ToPagedList(
            users.OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id),
            parameters.PageNumber,
            parameters.PageSize);
    }

    public async Task SetBanAsync(int userId, bool isBanned, string? reason, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        await context.Users
            .Where(x => x.Id == userId)
            .ExecuteUpdateAsync(
                x => x.SetProperty(u => u.IsBanned, isBanned)
                      .SetProperty(u => u.BannedAt, isBanned ? now : (DateTime?)null)
                      .SetProperty(u => u.BanReason, isBanned ? reason : null),
                cancellationToken);
    }

    public async Task SetTimeoutAsync(int userId, DateTime? until, string reason, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        await context.Users
            .Where(x => x.Id == userId)
            .ExecuteUpdateAsync(
                x => x.SetProperty(u => u.IsTimedOut, true)
                      .SetProperty(u => u.TimeoutUntil, until)
                      .SetProperty(u => u.TimeoutReason, reason)
                      .SetProperty(u => u.TimeoutAt, now),
                cancellationToken);
    }

    public async Task ClearTimeoutAsync(int userId, CancellationToken cancellationToken)
    {
        await context.Users
            .Where(x => x.Id == userId)
            .ExecuteUpdateAsync(
                x => x.SetProperty(u => u.IsTimedOut, false)
                      .SetProperty(u => u.TimeoutUntil, (DateTime?)null)
                      .SetProperty(u => u.TimeoutReason, (string?)null)
                      .SetProperty(u => u.TimeoutAt, (DateTime?)null),
                cancellationToken);
    }

    public async Task SetRoleAsync(int userId, Role role, CancellationToken cancellationToken)
    {
        await context.Users
            .Where(x => x.Id == userId)
            .ExecuteUpdateAsync(x => x.SetProperty(u => u.Role, role), cancellationToken);
    }

    public async Task DeleteUserWithContentAsync(int userId, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var reviewedBusinessIds = await context.Reviews
            .Where(x => x.AuthorId == userId)
            .Select(x => x.BusinessId)
            .ToListAsync(cancellationToken);

        var commentedReviews = await context.Comments
            .Where(x => x.AuthorId == userId)
            .Select(x => new { x.BusinessId, x.ReviewAuthorId })
            .Distinct()
            .ToListAsync(cancellationToken);

        await context.Comments.Where(x => x.AuthorId == userId).ExecuteDeleteAsync(cancellationToken);
        await context.Reviews.Where(x => x.AuthorId == userId).ExecuteDeleteAsync(cancellationToken);
        await context.Reports
            .Where(x => (x.TargetType == ReportTargetType.User && x.TargetId == userId)
                        || (x.TargetType == ReportTargetType.Review && x.TargetId == userId))
            .ExecuteDeleteAsync(cancellationToken);

        var avatarId = await context.Users
            .Where(x => x.Id == userId)
            .Select(x => x.AvatarId)
            .FirstOrDefaultAsync(cancellationToken);

        await context.Users.Where(x => x.Id == userId).ExecuteDeleteAsync(cancellationToken);

        if (avatarId is not null)
        {
            await context.DataFiles.Where(x => x.Id == avatarId).ExecuteDeleteAsync(cancellationToken);
        }

        foreach (var businessId in reviewedBusinessIds.Distinct())
        {
            var reviews = context.Reviews.Where(x => x.BusinessId == businessId);
            var count = await reviews.CountAsync(cancellationToken);
            var average = count == 0 ? 0f : (float)await reviews.AverageAsync(x => (double)x.Grade, cancellationToken);

            await context.Businesses
                .Where(x => x.Id == businessId)
                .ExecuteUpdateAsync(
                    x => x.SetProperty(b => b.ReviewsCount, (uint)count).SetProperty(b => b.Rating, average),
                    cancellationToken);
        }

        foreach (var review in commentedReviews)
        {
            var count = await context.Comments.CountAsync(
                x => x.BusinessId == review.BusinessId && x.ReviewAuthorId == review.ReviewAuthorId,
                cancellationToken);

            await context.Reviews
                .Where(x => x.BusinessId == review.BusinessId && x.AuthorId == review.ReviewAuthorId)
                .ExecuteUpdateAsync(x => x.SetProperty(r => r.CommentsCount, (uint)count), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<bool> UserExistsAsync(int id, CancellationToken cancellationToken)
    {
        return await userManager.Users.AnyAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<bool> UserEmailExistsAsync(string userEmail, CancellationToken cancellationToken)
    {
        return await userManager.FindByEmailAsync(userEmail) != null;
    }

    public async Task<bool> NewUserEmailIsFreeAsync(int userId, string userEmail, CancellationToken cancellationToken)
    {
        return !(await context.Users.AnyAsync(x => x.Email == userEmail && x.Id != userId, cancellationToken));
    }

    public async Task<int> GetUserIdByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return await context.Users.Where(x => x.Email == email).Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<int?> GetAvatarIdIfExistsAsync(int userId, CancellationToken cancellationToken)
    {
        return await context.Users
            .Where(x => x.Id == userId)
            .Select(x => x.AvatarId)
            .FirstOrDefaultAsync(cancellationToken);
    }
}