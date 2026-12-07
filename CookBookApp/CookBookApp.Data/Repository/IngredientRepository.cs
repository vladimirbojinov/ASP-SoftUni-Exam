using CookBookApp.Models;
using CookBookApp.Data.Repository.Common;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Ingredient;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace CookBookApp.Data.Repository;

public class IngredientRepository(CookBookDbContext dbContext)
    : BaseRepository<Ingredient>(dbContext), IIngredientRepository
{
    public async Task<bool> ExistsByNameAsync(string name)
    {
        return await DbSet.AnyAsync(i => i.Name.ToLower(CultureInfo.CurrentCulture) == name.ToLower(CultureInfo.CurrentCulture));
    }

    public async Task<Ingredient?> FindByIdAsync(int id)
    {
        return await DbSet.FindAsync(id);
    }

    public async Task<IngredientDropDownModel[]> GetDropDownAsync()
    {
        return await DbSet
            .AsNoTracking()
            .OrderBy(i => i.Name)
            .Select(i => new IngredientDropDownModel()
            {
                Id = i.Id,
                Name = i.Name
            })
            .ToArrayAsync();
    }

    public async Task<Ingredient?> GetFullIngredientAsync(int id)
    {
        return await DbSet
            .Include(i => i.RecipesIngredients)
            .FirstOrDefaultAsync(i => i.Id == id);
    }
}
