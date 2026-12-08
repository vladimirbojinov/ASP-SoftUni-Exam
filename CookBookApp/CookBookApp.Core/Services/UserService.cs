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
        pageNumber = Math.Max(pageNumber, 1);

        int totalCount = await userManager.Users.CountAsync();

        ApplicationUser[] pageUsers = await userManager.Users
            .OrderBy(u => u.UserName)
            .ThenBy(u => u.Id)
            .Skip((pageNumber - 1) * UserPageSize)
            .Take(UserPageSize)
            .ToArrayAsync();

        HashSet<string> adminIds = (await userManager.GetUsersInRoleAsync(Administrator))
            .Select(u => u.Id)
            .ToHashSet();

        UserIndexModel[] models = pageUsers
            .Select(u => new UserIndexModel
            {
                Id = u.Id,
                UserName = u.UserName ?? "N/A",
                IsAdmin = adminIds.Contains(u.Id)
            })
            .ToArray();

        return new PaginationResult<UserIndexModel>(models, totalCount, pageNumber, UserPageSize);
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

        if (await userManager.IsInRoleAsync(user, Administrator) == false)
        {
            return new ModelResponse
            {
                Status = ResponseStatus.InvalidOperation,
                Message = "User is not an administrator."
            };
        }

        await userManager.RemoveFromRoleAsync(user, Administrator);
        await userManager.AddToRoleAsync(user, User);

        return new ModelResponse() { Status = ResponseStatus.Success };
    }
}
