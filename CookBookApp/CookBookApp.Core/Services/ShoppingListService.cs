using CookBookApp.Core.Common;
using CookBookApp.Core.Contracts;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.ShoppingList;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Enums;
using CookBookApp.Models;
using Microsoft.EntityFrameworkCore;
using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;

namespace CookBookApp.Core.Services;

public class ShoppingListService(
    IShoppingListRepository shoppingListRepository,
    IRecipeIngredientRepository recipeIngredientRepository
    ) : IShoppingListService
{
    public async Task<PaginationResult<ShoppingListIndexModel>> GetShoppingListIndexAsync(string userId, int pageNumber)
    {
        IQueryable<ShoppingList> shoppingList = 
            shoppingListRepository.GetAllAsNoTracking().Where(sl => sl.UserId == userId);

        return new PaginationResult<ShoppingListIndexModel>(
            shoppingList
                .OrderBy(sl => sl.Ingredient.Name)
                .ThenBy(sl => sl.Id)
                .Select(sl => new ShoppingListIndexModel
                {
                    Id = sl.Id,
                    IngredientName = sl.Ingredient.Name,
                    IsChecked = sl.IsChecked,
                    Quantity = sl.Quantity,
                    MeasurementUnit = sl.MeasurementUnit
                })
                .Skip((pageNumber - 1) * ShoppingListPageSize)
                .Take(ShoppingListPageSize)
                .ToArray(),
                shoppingList.Count(),
                pageNumber,
                ShoppingListPageSize
            );
    }

    public async Task AddFromRecipeAsync(string userId, int recipeId)
    {
        ShoppingListCreateModel[] newShoppingList =
            await recipeIngredientRepository
            .GetAllAsNoTracking()
            .Where(ri => ri.RecipeId == recipeId)
            .Select(ri => new ShoppingListCreateModel
            {
                IngredientId = ri.IngredientId,
                IsChecked = false,
                Quantity = ri.Quantity,
                MeasurementUnit = ri.MeasurementUnit
            })
            .ToArrayAsync();

        ShoppingList[] currentShoppingList = await shoppingListRepository
            .GetAll()
            .Where(sl => sl.UserId == userId)
            .ToArrayAsync();

        foreach (ShoppingListCreateModel model in newShoppingList)
        {
            ShoppingList? existingShoppingRow = currentShoppingList
                .FirstOrDefault(sl => sl.IngredientId == model.IngredientId &&
                                sl.MeasurementUnit == model.MeasurementUnit);

            if (existingShoppingRow is null)
            {
                ShoppingList shoppingList = new()
                {
                    UserId = userId,
                    IngredientId = model.IngredientId,
                    IsChecked = model.IsChecked,
                    Quantity = model.Quantity,
                    MeasurementUnit = model.MeasurementUnit
                };

                await shoppingListRepository.AddAsync(shoppingList);
            }
            else
            {
                 existingShoppingRow.Quantity += model.Quantity;
            }

            await shoppingListRepository.SaveChangesAsync();
        }
    }
}
