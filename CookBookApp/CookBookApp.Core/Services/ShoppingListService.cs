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
}
