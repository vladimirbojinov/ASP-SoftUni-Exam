using CookBookApp.Core.Common;
using CookBookApp.DTOs.Recipe;
using CookBookApp.GCommon.Common;

namespace CookBookApp.Core.Contracts;

public interface IRecipeService
{
    Task<PaginationResult<RecipeIndexModel>> GetRecipeForIndexAsync(string userId, int pageNumber);

    Task<ModelResponse<RecipeDetailsModel?>> GetRecipeForDetailsAsync(int recipeId, string userId);

    Task<RecipeCreateModel> GetRecipeForCreateAsync();

    Task<ModelResponse<RecipeEditModel?>> GetRecipeForEditAsync(int recipeId, string userId);

    Task<ModelResponse<RecipeDeleteModel?>> GetRecipeForDeleteAsync(int recipeId, string userId);

    Task<PaginationResult<RecipeIndexModel>> SearchAsync(int pageNumber, string? nameFilter, int? categoryId, string userId);

    Task<ModelResponse> DeleteRecipeAsync(int recipeId, string userId);

    Task<ModelResponse> CreateRecipeAsync(RecipeCreateModel model, string userId);

    Task<ModelResponse> EditRecipeAsync(RecipeEditModel model, string userId);
}
