using CookBookApp.Core.Common;
using CookBookApp.DTOs.User;
using CookBookApp.GCommon.Common;

namespace CookBookApp.Core.Contracts;

public interface IUserService
{
    Task<PaginationResult<UserIndexModel>> GetUserForIndexAsync(int pageNumber);

    Task<ModelResponse> PromoteUserAsync(string userId);

    Task<ModelResponse> DemoteUserAsync(string userId, string currentUserId);
}
