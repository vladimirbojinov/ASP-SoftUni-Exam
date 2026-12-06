using CookBookApp.Core.Common;
using CookBookApp.DTOs.Ingredient;

namespace CookBookApp.Core.Contracts;

public interface IRecipeIngredientService
{
    Task<IngredientInputViewModel[]> GetRecipeIngredientAsync(int recipeId);

    Task<ModelResponse> AddRecipeIngredientAsync(int recipeId, IngredientAddRow newIngredient);

    Task<ModelResponse> RemoveRecipeIngredientAsync(int recipeId, int ingredientId);
}