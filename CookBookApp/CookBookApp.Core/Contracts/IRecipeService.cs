using CookBookApp.Core.Common;
using CookBookApp.DTOs.Recipe;

namespace CookBookApp.Core.Contracts;

public interface IRecipeService
{
    Task<RecipeIndexModel[]> GetRecipeForIndexAsync(string userId);

    Task<ModelResponse<RecipeDetailsModel?>> GetRecipeForDetailsAsync(int recipeId, string userId);

    Task<RecipeCreateModel> GetRecipeForCreateAsync();

    Task<ModelResponse<RecipeEditModel?>> GetRecipeForEditAsync(int recipeId, string userId);

    Task<ModelResponse<RecipeDeleteModel?>> GetRecipeForDeleteAsync(int recipeId, string userId);

    Task<RecipeIndexModel[]> SearchAsync(string? nameFilter, int? categoryId);

    Task DeleteRecipeAsync(int recipeId);

    Task<ModelResponse> CreateRecipeAsync(RecipeCreateModel model, string userId);

    Task<ModelResponse> EditRecipeAsync(RecipeEditModel model);
}
