using CookBookApp.DTOs.Category;
using CookBookApp.GCommon.Common;
using CookBookApp.Models;

namespace CookBookApp.Core.Contracts;

public interface ICategoryService
{
    Task<PaginationResult<CategoryIndexModel>> GetCategoryForIndexAsync(int pageNumber);

    Task<CategoryCreateModel> GetCategoryForCreateAsync();

    Task<CategoryEditModel> GetCategoryForEditAsync(int id);

    Task<CategoryDeleteModel> GetCategoryForDeleteAsync(int id);

    Task CreateCategoryAsync(CategoryCreateModel model);

    Task EditCategoryAsync(CategoryEditModel model);

    Task DeleteCategoryAsync(int id);

    Task<CategoryDropDownModel[]> GetDropDownAsync();
}
