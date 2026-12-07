using CookBookApp.DTOs.Ingredient;
using CookBookApp.GCommon.Common;

namespace CookBookApp.Core.Contracts;

public interface IIngredientService
{
    Task<PaginationResult<IngredientIndexModel>> GetIngredientForIndexAsync(int pageNumber);

    Task<IngredientCreateModel> GetIngredientForCreateAsync();

    Task<IngredientEditModel> GetIngredientForEditAsync(int id);

    Task<IngredientDeleteModel> GetIngredientForDeleteAsync(int id);

    Task CreateIngredientAsync(IngredientCreateModel model);

    Task EditIngredientAsync(IngredientEditModel model);

    Task DeleteIngredientAsync(int id);

    Task<IngredientDropDownModel[]> GetDropDownAsync();
}
