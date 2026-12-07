using CookBookApp.DTOs.Category;
using CookBookApp.Models;

namespace CookBookApp.Data.Repository.Contracts;

public interface ICategoryRepository : IRepository<Category>
{
    Task<bool> ExistsByIdAsync(int id);

    Task<bool> ExistsByNameAsync(string name);

    Task<Category?> GetByIdAsync(int id);

    Task<CategoryDropDownModel[]> GetDropDownAsync();

    Task<Category?> GetFullCategoryAsync(int id);
}
