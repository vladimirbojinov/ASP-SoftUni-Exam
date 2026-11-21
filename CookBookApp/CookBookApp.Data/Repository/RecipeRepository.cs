using CookBookApp.Models;
using CookBookApp.Data.Repository.Common;
using CookBookApp.Data.Repository.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CookBookApp.Data.Repository;

public class RecipeRepository(CookBookDbContext dbContext)
    : BaseRepository<Recipe>(dbContext), IRecipeRepository
{
    public async Task<Recipe?> GetByIdAsync(int id)
    {
        return await DbSet.FindAsync(id);
    }

    public async Task<Recipe?> GetFullRecipeAsync(int id)
    {
        return await DbSet
            .AsNoTracking()
            .Include(r => r.Category)
            .Include(r => r.RecipesIngredients)
            .ThenInclude(r => r.Ingredient)
            .SingleOrDefaultAsync(r => r.Id == id);
    }
}
