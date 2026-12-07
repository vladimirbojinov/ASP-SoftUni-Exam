using CookBookApp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CookBookApp.Data;

public class CookBookDbContext(DbContextOptions<CookBookDbContext> options) : IdentityDbContext<ApplicationUser>(options) 
{
    public DbSet<Category> Categories { get; set; } = null!;

    public DbSet<Ingredient> Ingredients { get; set; } = null!;

    public DbSet<Recipe> Recipes { get; set; } = null!;

    public DbSet<RecipeIngredient> RecipesIngredients { get; set; } = null!;

    public DbSet<ShoppingList> ShoppingLists { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(CookBookDbContext).Assembly);
    }
}
