using CookBookApp.Core.Common;
using CookBookApp.Core.Contracts;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.DTOs.Recipe;
using CookBookApp.GCommon.Enums;
using CookBookApp.Models;
using Microsoft.EntityFrameworkCore;
using static CookBookApp.GCommon.Constants.ApplicationConstants;

namespace CookBookApp.Core.Services;

public class RecipeService(
    IRecipeRepository recipeRepository,
    ICategoryRepository categoryRepository,
    IIngredientRepository ingredientRepository
) : IRecipeService
{
    public async Task<ModelResponse> CreateRecipeAsync(RecipeCreateModel model, string userId)
    {
        if (await categoryRepository.ExistsByIdAsync(model.CategoryId) == false)
            return new ModelResponse() {
                Status = ResponseStatus.InvalidOperation,
                Message = "Category wasn't selected!"
            };

        Recipe recipe = new()
        {
            Name = model.Name.Trim(),
            Instructions = model.Instructions.Trim(),
            PrepTime = model.PrepTime,
            CookTime = model.CookTime,
            Servings = model.Servings,
            ImageUrl = model.ImageUrl?.Trim(),
            CategoryId = model.CategoryId,
            CreatedByUserId = userId
        };

        await recipeRepository.AddAsync(recipe);
        await recipeRepository.SaveChangesAsync();

        return new ModelResponse() { Status = ResponseStatus.Success };
    }

    public async Task<ModelResponse> EditRecipeAsync(RecipeEditModel model)
    {
        Recipe? recipe = await recipeRepository.GetByIdAsync(model.Id);

        if (recipe is null)
            return new ModelResponse() { Status = ResponseStatus.NotFound };

        if (await categoryRepository.ExistsByIdAsync(model.CategoryId) == false)
            return new ModelResponse() {
                Status = ResponseStatus.InvalidOperation,
                Message = "Category wasn't selected!"
            };

        if (model.ImageUrl is null) recipe.ImageUrl = null;
        else recipe.ImageUrl = model.ImageUrl?.Trim();

        recipe.Instructions = string.Join('\n',
            model.Instructions.Trim()
            .Split('\n', StringSplitOptions.TrimEntries)
            .Where(line => line.Length > 0));

        recipe.Name = model.Name.Trim();
        recipe.PrepTime = model.PrepTime;
        recipe.CookTime = model.CookTime;
        recipe.Servings = model.Servings;
        recipe.CategoryId = model.CategoryId;

        await recipeRepository.SaveChangesAsync();

        return new ModelResponse() { Status = ResponseStatus.Success };
    }

    public async Task<RecipeIndexModel[]> SearchAsync(string? nameFilter, int? categoryId)
    {
        IQueryable<Recipe> recipesQuery = recipeRepository.GetAllAsNoTracking();

        if (string.IsNullOrEmpty(nameFilter) == false)
        {
            recipesQuery = recipesQuery
                .Where(r => r.Name.Contains(nameFilter));
        }

        if (categoryId != 0)
        {
            recipesQuery = recipesQuery
                .Where(r => r.CategoryId == categoryId);
        }

        var filteredRecipes = await recipesQuery
            .OrderBy(r => r.Name)
            .Select(r => new RecipeIndexModel()
            {
                Id = r.Id,
                Name = r.Name,
                ImageUrl = r.ImageUrl ?? DefaultImageUrl,
                PrepTime = r.PrepTime,
                CookTime = r.CookTime,
                Servings = r.Servings,
                IngredientCount = r.RecipesIngredients.Count(),
                CategoryName = r.Category.Name
            })
            .ToArrayAsync();

        return filteredRecipes;
    }

    public async Task DeleteRecipeAsync(int recipeId)
    {
        Recipe? recipe = await recipeRepository.GetByIdAsync(recipeId);

        recipeRepository.Remove(recipe);
        await recipeRepository.SaveChangesAsync();
    }

    public async Task<ModelResponse<RecipeDetailsModel?>> GetRecipeForDetailsAsync(int recipeId, string userId)
    {
        Recipe? recipe = await recipeRepository.GetFullRecipeAsync(recipeId);

        if (recipe is null) return new ModelResponse<RecipeDetailsModel?>() { Status = ResponseStatus.NotFound };
        if (recipe.CreatedByUserId != userId) return new ModelResponse<RecipeDetailsModel?>() { Status = ResponseStatus.Forbidden };

        RecipeDetailsModel model = new()
        {
            Id = recipe.Id,
            Name = recipe.Name,
            ImageUrl = recipe.ImageUrl ?? DefaultImageUrl,
            CategoryName = recipe.Category.Name,
            Instructions = recipe.Instructions,
            PrepTime = recipe.PrepTime,
            CookTime = recipe.CookTime,
            TotalTime = recipe.PrepTime + recipe.CookTime,
            Servings = recipe.Servings,
            Ingredients = recipe.RecipesIngredients
                .Select(ri => new IngredientDetailsModel()
                {
                    Name = ri.Ingredient.Name.Trim(),
                    Quantity = ri.Quantity.ToString("0.###"),
                    MeasurementUnit = DisplayAbbreviatedUnit(ri.MeasurementUnit),
                    Note = ri.Note
                }).ToArray()
        };

        return new ModelResponse<RecipeDetailsModel?>() { Value = model, Status = ResponseStatus.Success };
    }

    public async Task<RecipeIndexModel[]> GetRecipeForIndexAsync(string userId)
    {
        return await recipeRepository
            .GetAllAsNoTracking()
            .OrderBy(r => r.Name)
            .Where(r => r.CreatedByUserId == userId)
            .Select(r => new RecipeIndexModel()
            {
                Id = r.Id,
                Name = r.Name,
                ImageUrl = r.ImageUrl ?? DefaultImageUrl,
                PrepTime = r.PrepTime,
                CookTime = r.CookTime,
                Servings = r.Servings,
                IngredientCount = r.RecipesIngredients.Count,
                CategoryName = r.Category.Name
            })
            .ToArrayAsync();
    }

    public async Task<RecipeCreateModel> GetRecipeForCreateAsync()
    {
        return new RecipeCreateModel()
        {
            PrepTime = 1,
            CookTime = 1,
            Servings = 1,
            CategoryDropDown = await categoryRepository.GetDropDownAsync()
        };
    }

    public async Task<ModelResponse<RecipeEditModel?>> GetRecipeForEditAsync(int recipeId, string userId)
    {
        Recipe? recipe = await recipeRepository.GetFullRecipeAsync(recipeId);

        if (recipe is null) return new ModelResponse<RecipeEditModel?>() { Status = ResponseStatus.NotFound };
        if (recipe.CreatedByUserId != userId) return new ModelResponse<RecipeEditModel?>() { Status = ResponseStatus.Forbidden };

        RecipeEditModel model = new()
        {
            Id = recipe.Id,
            Name = recipe.Name,
            Instructions = recipe.Instructions,
            PrepTime = recipe.PrepTime,
            CookTime = recipe.CookTime,
            Servings = recipe.Servings,
            ImageUrl = recipe.ImageUrl,
            Ingredients = recipe.RecipesIngredients
                .Select(ri => new IngredientInputViewModel()
                {
                    Id = ri.IngredientId,
                    Name = ri.Ingredient.Name,
                    Quantity = ri.Quantity,
                    MeasurementUnit = ri.MeasurementUnit,
                    Note = ri.Note,
                })
                .OrderBy(vm => vm.Name)
                .ToArray(),
            IngredientDropDowns = await ingredientRepository.GetDropDownAsync(),
            CategoryId = recipe.CategoryId,
            CategoryDropDown = await categoryRepository.GetDropDownAsync()
        };

        return new ModelResponse<RecipeEditModel?>() { Status = ResponseStatus.Success, Value = model };
    }

    public async Task<ModelResponse<RecipeDeleteModel?>> GetRecipeForDeleteAsync(int recipeId, string userId)
    {
        Recipe? recipe = await recipeRepository.GetByIdAsync(recipeId);

        if (recipe is null) return new ModelResponse<RecipeDeleteModel?>() { Status = ResponseStatus.NotFound };
        if (recipe.CreatedByUserId != userId) return new ModelResponse<RecipeDeleteModel?>() { Status = ResponseStatus.Forbidden };

        RecipeDeleteModel model = new()
        {
            Id = recipeId,
            Name = recipe.Name,
        };

        return new ModelResponse<RecipeDeleteModel?>() { Status = ResponseStatus.Success, Value = model };
    }

    private string? DisplayAbbreviatedUnit(MeasurementUnit measurementUnit)
    {
        return measurementUnit switch
        {
            MeasurementUnit.Milliliter => "mL",
            MeasurementUnit.Liter => "l",
            MeasurementUnit.Gram => "g",
            MeasurementUnit.Kilogram => "kg",
            MeasurementUnit.Teaspoon => "tsp",
            MeasurementUnit.Tablespoon => "tbsp",
            MeasurementUnit.Cup => "c",
            MeasurementUnit.Pint => "pt",
            MeasurementUnit.Quart => "qt",
            MeasurementUnit.Gallon => "gal",
            MeasurementUnit.Ounce => "oz",
            MeasurementUnit.Fluidounce => "fl oz",
            MeasurementUnit.Pound => "lb",
            _ => null
        };
    }
}
