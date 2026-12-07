using CookBookApp.Core.Common;
using CookBookApp.Core.Contracts;
using CookBookApp.DTOs.ShoppingList;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CookBookApp.Web.Controllers;

public class ShoppingListController(IShoppingListService shoppingListService) : ApplicationController
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        PaginationResult<ShoppingListIndexModel> paginatedShoppingList =
            await shoppingListService.GetShoppingListIndexAsync(GetUserId()!, page);

        ViewBag.CheckedItems = paginatedShoppingList.Values.Count(x => x.IsChecked);

        return View(paginatedShoppingList);
    }

    [HttpPost]
    public async Task<IActionResult> AddFromRecipe(int recipeId)
    {
        await shoppingListService.AddFromRecipeAsync(GetUserId()!, recipeId);

        return RedirectToAction(nameof(Index));
    }
}
