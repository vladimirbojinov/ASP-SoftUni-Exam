using CookBookApp.Models;
using CookBookApp.DTOs.Recipe;

namespace CookBookApp.Core.Contracts;

public interface IRecipeService
{
    Task<RecipeIndexModel[]> GetRecipeForIndexAsync();

    Task<RecipeDetailsModel?> GetRecipeForDetailsAsync(int id);

    Task<RecipeInputModel> GetRecipeForCreateAsync();

    Task<RecipeInputModel?> GetRecipeForEditAsync(int id);

    Task<RecipeDeleteModel?> GetRecipeForDeleteAsync(int id);

    Task<RecipeIndexModel[]> SearchAsync(string? nameFilter, int? categoryId);

    Task<bool> DeleteRecipeAsync(int id);

    Task CreateRecipeAsync(RecipeInputModel model);

    Task EditRecipeAsync(RecipeInputModel model);
}
