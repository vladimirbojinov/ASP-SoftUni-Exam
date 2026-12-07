using CookBookApp.Core.Common;
using CookBookApp.Core.Contracts;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.GCommon.Enums;
using CookBookApp.Models;
using Microsoft.EntityFrameworkCore;

namespace CookBookApp.Core.Services;

public class RecipeIngredientService(
        IRecipeIngredientRepository recipeIngredientRepository,
        IIngredientRepository ingredientRepository,
        IRecipeRepository recipeRepository
    ) : IRecipeIngredientService
{
    public async Task<ModelResponse> AddRecipeIngredientAsync(int recipeId, IngredientAddRowModel newIngredient)
    {
        Recipe? recipe = await recipeRepository.GetByIdAsync(recipeId);

        if (recipe is null) 
            return new ModelResponse() { Status = ResponseStatus.NotFound };

        Ingredient? ingredient = await ingredientRepository.FindByIdAsync(newIngredient.Id);

        if (ingredient is null)
            return new ModelResponse() { Status = ResponseStatus.NotFound };

        bool isIngredientDuplicate = await recipeIngredientRepository.GetAll()
            .AnyAsync(ri => ri.RecipeId == recipeId && ri.IngredientId == newIngredient.Id);

        if (isIngredientDuplicate)
        {
            return new ModelResponse() { 
                Status = ResponseStatus.InvalidOperation,
                Message = "Ingredient is already added to the recipe!"
            };
        }

        await recipeIngredientRepository.AddAsync(new RecipeIngredient
        {
            RecipeId = recipeId,
            IngredientId = newIngredient.Id,
            Quantity = newIngredient.Quantity,
            MeasurementUnit = newIngredient.MeasurementUnit,
            Note = newIngredient.Note?.Trim()
        });

        await recipeIngredientRepository.SaveChangesAsync();
        return new ModelResponse() { Status = ResponseStatus.Success };
    }

    public async Task<IngredientInputModel[]> GetRecipeIngredientAsync(int recipeId)
    {
        IngredientInputModel[] recipeIngredients = await recipeIngredientRepository
            .GetAllAsNoTracking()
            .Where(ri => ri.RecipeId == recipeId)
            .OrderBy(ri => ri.Ingredient.Name)
            .Select(ri => new IngredientInputModel
            {
                Id = ri.IngredientId,
                Name = ri.Ingredient.Name,
                Quantity = ri.Quantity,
                MeasurementUnit = ri.MeasurementUnit,
                Note = ri.Note
            })
            .ToArrayAsync();

        return recipeIngredients;
    }

    public async Task<ModelResponse> RemoveRecipeIngredientAsync(int recipeId, int ingredientId)
    {
        Recipe? recipe = await recipeRepository.GetByIdAsync(recipeId);

        if (recipe is null)
            return new ModelResponse() { Status = ResponseStatus.NotFound };

        Ingredient? ingredient = await ingredientRepository.FindByIdAsync(ingredientId);

        if (ingredient is null)
            return new ModelResponse() { Status = ResponseStatus.NotFound };

        RecipeIngredient? recipeIngredientToRemove = await recipeIngredientRepository
            .GetAllAsNoTracking()
            .Where(ri => ri.Recipe.Id == recipe.Id && ri.Ingredient.Id == ingredient.Id)
            .FirstOrDefaultAsync();

        if (recipeIngredientToRemove is null)
            return new ModelResponse() { Status = ResponseStatus.NotFound };

        recipeIngredientRepository.Remove(recipeIngredientToRemove);
        await recipeIngredientRepository.SaveChangesAsync();

        return new ModelResponse() { Status = ResponseStatus.Success };
    }
}
