using CookBookApp.Core.Common;
using CookBookApp.DTOs.ShoppingList;
using CookBookApp.GCommon.Common;

namespace CookBookApp.Core.Contracts;

public interface IShoppingListService
{
    Task<PaginationResult<ShoppingListIndexModel>> GetShoppingListIndexAsync(string userId, int pageNumber);

    Task AddFromRecipeAsync(string userId, int recipeId);

    Task<ModelResponse> RemoveAsync(string userId, int shoppingRowId);

    Task<ModelResponse> ToggleCheckedAsync(string userId, int shoppingRowId);

    Task RemoveCheckedAsync(string userId);

    Task ClearAllAsync(string userId);
}
