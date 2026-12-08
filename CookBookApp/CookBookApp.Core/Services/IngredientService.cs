using CookBookApp.Core.Contracts;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.GCommon.Common;
using CookBookApp.Models;
using Microsoft.EntityFrameworkCore;
using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;

namespace CookBookApp.Core.Services;

public class IngredientService(IIngredientRepository ingredientRepository) : IIngredientService
{
    public async Task CreateIngredientAsync(IngredientCreateModel model)
    {
        if (await ingredientRepository.ExistsByNameAsync(model.Name.Trim()))
            throw new InvalidOperationException("Ingredient already exists!");

        await ingredientRepository.AddAsync(new Ingredient()
        {
            Name = model.Name.Trim()
        });

        await ingredientRepository.SaveChangesAsync();
    }

    public async Task DeleteIngredientAsync(int id)
    {
        Ingredient ingredient = await ingredientRepository.GetByIdAsync(id)
            ?? throw new ArgumentException("Ingredient not found!");

        ingredientRepository.Remove(ingredient);
        await ingredientRepository.SaveChangesAsync();
    }

    public async Task EditIngredientAsync(IngredientEditModel model)
    {
        Ingredient ingredient = await ingredientRepository.GetByIdAsync(model.Id)
        ?? throw new ArgumentException("Ingredient not found!");

        bool alreadyExists = await ingredientRepository
            .GetAllAsNoTracking()
            .AnyAsync(i => i.Id != model.Id && i.Name.ToLower() == model.Name.Trim().ToLower());

        if (alreadyExists)
            throw new InvalidOperationException("Ingredient already exists!");

        ingredient.Name = model.Name.Trim();
        await ingredientRepository.SaveChangesAsync();
    }

    public async Task<IngredientCreateModel> GetIngredientForCreateAsync()
    {
        return new IngredientCreateModel();
    }

    public async Task<IngredientDeleteModel> GetIngredientForDeleteAsync(int id)
    {
        Ingredient ingredient = await ingredientRepository.GetFullIngredientAsync(id)
            ?? throw new ArgumentException("Ingredient not found!");

        return new IngredientDeleteModel()
        {
            Id = ingredient.Id,
            Name = ingredient.Name,
            RecipesCount = ingredient.RecipesIngredients.Count
        };
    }

    public async Task<IngredientEditModel> GetIngredientForEditAsync(int id)
    {
        Ingredient ingredient = await ingredientRepository.GetByIdAsync(id)
            ?? throw new ArgumentException("Ingredient not found!");

        return new IngredientEditModel()
        {
            Id = ingredient.Id,
            Name = ingredient.Name
        };
    }

    public async Task<PaginationResult<IngredientIndexModel>> GetIngredientForIndexAsync(int pageNumber)
    {
        pageNumber = Math.Max(pageNumber, 1);

        IQueryable<Ingredient> ingredients = ingredientRepository.GetAllAsNoTracking();

        return new PaginationResult<IngredientIndexModel>(
            await ingredients
                .OrderBy(i => i.Name)
                .ThenBy(i => i.Id)
                .Select(i => new IngredientIndexModel()
                {
                    Id = i.Id,
                    Name = i.Name,
                    RecipesCount = i.RecipesIngredients.Count
                })
                .Skip((pageNumber - 1) * IngredientPageSize)
                .Take(IngredientPageSize)
                .ToArrayAsync(),
            await ingredients.CountAsync(),
            pageNumber,
            IngredientPageSize
        );
    }

    public async Task<IngredientDropDownModel[]> GetDropDownAsync()
    {
        return await ingredientRepository.GetDropDownAsync();
    }
}
