using CookBookApp.Data.Repository.Common;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.Models;
using Microsoft.EntityFrameworkCore;

namespace CookBookApp.Data.Repository;

public class IngredientRepository(CookBookDbContext dbContext)
    : BaseRepository<Ingredient>(dbContext), IIngredientRepository
{
    public async Task<bool> ExistsByNameAsync(string name)
    {
        return await DbSet.AnyAsync(c => c.Name.ToLower() == name.Trim().ToLowerInvariant());
    }

    public async Task<Ingredient?> GetByIdAsync(int id)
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
            .AsNoTracking()
            .Include(i => i.RecipesIngredients)
            .FirstOrDefaultAsync(i => i.Id == id);
    }
}
