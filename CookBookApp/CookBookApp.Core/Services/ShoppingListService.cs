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
        pageNumber = Math.Max(pageNumber, 1);

        IQueryable<ShoppingList> shoppingList =
            shoppingListRepository.GetAllAsNoTracking().Where(sl => sl.UserId == userId);

        return new PaginationResult<ShoppingListIndexModel>(
            await shoppingList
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
                .ToArrayAsync(),
                await shoppingList.CountAsync(),
                pageNumber,
                ShoppingListPageSize
            );
    }

    public async Task AddFromRecipeAsync(string userId, int recipeId)
    {
        ShoppingListCreateModel[] newShoppingList =
            await recipeIngredientRepository
            .GetAllAsNoTracking()
            .Where(ri => ri.RecipeId == recipeId &&
                   ri.Recipe.CreatedByUserId == userId)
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

        }

        await shoppingListRepository.SaveChangesAsync();
    }

    public async Task<ModelResponse> RemoveAsync(string userId, int shoppingRowId)
    {
        ShoppingList? shoppingRow = await shoppingListRepository
            .GetAllAsNoTracking()
            .FirstOrDefaultAsync(sl => sl.Id == shoppingRowId && sl.UserId == userId);

        if (shoppingRow is null)
        {
            return new ModelResponse
            {
                Status = ResponseStatus.NotFound,
                Message = "Shopping row not found."
            };
        }

        shoppingListRepository.Remove(shoppingRow);
        await shoppingListRepository.SaveChangesAsync();

        return new ModelResponse
        {
            Status = ResponseStatus.Success,
            Message = "Shopping row removed successfully."
        };
    }

    public async Task<ModelResponse> ToggleCheckedAsync(string userId, int shoppingRowId)
    {
        ShoppingList? shoppingRow = await shoppingListRepository
            .GetAll()
            .FirstOrDefaultAsync(sl => sl.Id == shoppingRowId && sl.UserId == userId);

        if (shoppingRow is null)
        {
            return new ModelResponse
            {
                Status = ResponseStatus.NotFound,
                Message = "Shopping row not found."
            };
        }

        shoppingRow.IsChecked = !shoppingRow.IsChecked;
        await shoppingListRepository.SaveChangesAsync();

        return new ModelResponse
        {
            Status = ResponseStatus.Success,
            Message = "Shopping row checked status toggled successfully."
        };
    }

    public async Task RemoveCheckedAsync(string userId)
    {
        IQueryable<ShoppingList> checkedItems = shoppingListRepository
            .GetAllAsNoTracking()
            .Where(sl => sl.UserId == userId && sl.IsChecked);

        shoppingListRepository.RemoveRange(checkedItems);
        await shoppingListRepository.SaveChangesAsync();
    }

    public async Task ClearAllAsync(string userId)
    {
        IQueryable<ShoppingList> shoppingListRows = shoppingListRepository
            .GetAllAsNoTracking()
            .Where(sl => sl.UserId == userId);

        shoppingListRepository.RemoveRange(shoppingListRows);
        await shoppingListRepository.SaveChangesAsync();
    }
}
