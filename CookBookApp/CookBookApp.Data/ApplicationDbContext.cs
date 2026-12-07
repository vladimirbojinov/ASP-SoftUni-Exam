using CookBookApp.Data.Configurations;
using CookBookApp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CookBookApp.Data;

public class CookBookDbContext(DbContextOptions<CookBookDbContext> options) : IdentityDbContext<ApplicationUser>(options) 
{
    public DbSet<Category> Categories { get; set; }

    public DbSet<Ingredient> Ingredients { get; set; }

    public DbSet<Recipe> Recipes { get; set; }

    public DbSet<RecipeIngredient> RecipesIngredients { get; set; }

    public DbSet<ShoppingList> ShoppingLists { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfiguration(new CategoryConfiguration());
        builder.ApplyConfiguration(new IngredientConfiguration());
        builder.ApplyConfiguration(new RecipeConfiguration());
        builder.ApplyConfiguration(new RecipeIngredientConfiguration());
    }
}
