using System.Globalization;
using CookBookApp.Core.Common;
using CookBookApp.Core.Contracts;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.DTOs.Recipe;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Enums;
using CookBookApp.Models;
using static CookBookApp.GCommon.Constants.ApplicationConstants;
using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;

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
        {
            return new ModelResponse() {
                Status = ResponseStatus.InvalidOperation,
                Message = "Category wasn't selected!"
            };
        }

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

    public async Task<ModelResponse> EditRecipeAsync(RecipeEditModel model, string userId)
    {
        Recipe? recipe = await recipeRepository.GetByIdAsync(model.Id);

        if (recipe is null)
            return new ModelResponse() { Status = ResponseStatus.NotFound };

        if (recipe.CreatedByUserId != userId)
            return new ModelResponse { Status = ResponseStatus.Forbidden };

        if (await categoryRepository.ExistsByIdAsync(model.CategoryId) == false)
        {
            return new ModelResponse() {
                Status = ResponseStatus.InvalidOperation,
                Message = "Category wasn't selected!"
            };
        }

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

    public async Task<PaginationResult<RecipeIndexModel>> SearchAsync(
        int pageNumber, string? nameFilter, int? categoryId, string userId)
    {
        if (pageNumber < 1) pageNumber = 1;

        IQueryable<Recipe> recipesQuery = recipeRepository
            .GetAllAsNoTracking().Where(r => r.CreatedByUserId == userId);

        if (!string.IsNullOrWhiteSpace(nameFilter))
        {
            recipesQuery = recipesQuery.Where(r => r.Name.Contains(nameFilter.Trim()));
        }

        if (categoryId is > 0)
        {
            recipesQuery = recipesQuery.Where(r => r.CategoryId == categoryId.Value);
        }

        int totalCount = recipesQuery.Count();

        RecipeIndexModel[] items = recipesQuery
            .OrderBy(r => r.Name)
            .ThenBy(r => r.Id)
            .Skip((pageNumber - 1) * RecipePageSize)
            .Take(RecipePageSize)
            .Select(r => new RecipeIndexModel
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
            .ToArray();

        return new PaginationResult<RecipeIndexModel>(items, totalCount, pageNumber, RecipePageSize);
    }

    public async Task<ModelResponse> DeleteRecipeAsync(int recipeId, string userId)
    {
        Recipe? recipe = await recipeRepository.GetByIdAsync(recipeId);

        if (recipe is null)
            return new ModelResponse { Status = ResponseStatus.NotFound };

        if (recipe.CreatedByUserId != userId)
            return new ModelResponse { Status = ResponseStatus.Forbidden };

        recipeRepository.Remove(recipe);
        await recipeRepository.SaveChangesAsync();
        return new ModelResponse { Status = ResponseStatus.Success };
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
                    Quantity = ri.Quantity.ToString("0.###", CultureInfo.InvariantCulture),
                    MeasurementUnit = DisplayAbbreviatedUnit(ri.MeasurementUnit),
                    Note = ri.Note
                }).ToArray()
        };

        return new ModelResponse<RecipeDetailsModel?>() { Value = model, Status = ResponseStatus.Success };
    }

    public async Task<PaginationResult<RecipeIndexModel>> GetRecipeForIndexAsync(string userId, int pageNumber)
    {
        pageNumber = Math.Max(pageNumber, 1);

        IQueryable<Recipe> recipes = recipeRepository
            .GetAllAsNoTracking().Where(r => r.CreatedByUserId == userId);

        return new PaginationResult<RecipeIndexModel>(
            recipes
                .OrderBy(r => r.Name)
                .ThenBy(r => r.Id)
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
                .Skip((pageNumber - 1) * RecipePageSize)
                .Take(RecipePageSize)
                .ToArray(),
            recipes.Count(),
            pageNumber,
            RecipePageSize
        );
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
                .Select(ri => new IngredientInputModel()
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

    private static string? DisplayAbbreviatedUnit(MeasurementUnit measurementUnit)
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
