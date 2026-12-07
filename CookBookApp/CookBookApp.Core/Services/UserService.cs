using CookBookApp.Core.Common;
using CookBookApp.Core.Contracts;
using CookBookApp.DTOs.User;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Enums;
using CookBookApp.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;
using static CookBookApp.GCommon.Constants.Roles;

namespace CookBookApp.Core.Services;

public class UserService(UserManager<ApplicationUser> userManager) : IUserService
{
    public async Task<PaginationResult<UserIndexModel>> GetUserForIndexAsync(int pageNumber)
    {
        ApplicationUser[] users = await userManager.Users.ToArrayAsync();

        return new PaginationResult<UserIndexModel>(
            users
                .OrderBy(u => u.UserName)
                .ThenBy(u => u.Id)
                .Select(u => new UserIndexModel
                {
                    Id = u.Id,
                    UserName = u.UserName ?? "N/A",
                    IsAdmin = userManager.IsInRoleAsync(u, Administrator).Result
                })
            .Skip((pageNumber - 1) * UserPageSize)
            .Take(UserPageSize)
            .ToArray(),
            users.Length,
            pageNumber,
            UserPageSize
        );
    }

    public async Task<ModelResponse> PromoteUserAsync(string userId)
    {
        ApplicationUser? user = await userManager.FindByIdAsync(userId);
        if (user is null) return new ModelResponse() { Status = ResponseStatus.NotFound, Message = "User not found!" };

        if (await userManager.IsInRoleAsync(user, Administrator))
        {
            return new ModelResponse() { Status = ResponseStatus.InvalidOperation, Message = "User is already an administrator." };
        }

        await userManager.AddToRoleAsync(user, Administrator);
        await userManager.RemoveFromRoleAsync(user, User);

        return new ModelResponse() { Status = ResponseStatus.Success };
    }

    public async Task<ModelResponse> DemoteUserAsync(string userId, string currentUserId)
    {
        ApplicationUser? user = await userManager.FindByIdAsync(userId);
        if (user is null) return new ModelResponse() { Status = ResponseStatus.NotFound, Message = "User not found!" };

        if (user.Id == currentUserId)
        {
            return new ModelResponse() { Status = ResponseStatus.InvalidOperation, Message = "You cannot demote yourself." };
        }

        await userManager.RemoveFromRoleAsync(user, Administrator);
        await userManager.AddToRoleAsync(user, User);

        return new ModelResponse() { Status = ResponseStatus.Success };
    }
}
