using CookBookApp.Core.Common;
using CookBookApp.DTOs.Ingredient;

namespace CookBookApp.Core.Contracts;

public interface IRecipeIngredientService
{
    Task<IngredientInputModel[]> GetRecipeIngredientAsync(int recipeId);

    Task<ModelResponse> AddRecipeIngredientAsync(int recipeId, IngredientAddRowModel newIngredient, string userId);

    Task<ModelResponse> RemoveRecipeIngredientAsync(int recipeId, int ingredientId, string userId);
}
