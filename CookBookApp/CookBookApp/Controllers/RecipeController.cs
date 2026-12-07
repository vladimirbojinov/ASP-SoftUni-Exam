using CookBookApp.Core.Common;
using CookBookApp.Core.Contracts;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.DTOs.Recipe;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CookBookApp.Web.Controllers;

public class RecipeController(
    IRecipeService recipeService,
    IRecipeIngredientService recipeIngredientService,
    ICategoryService categoryService,
    IIngredientService ingredientService
) : ApplicationController
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        PaginationResult<RecipeIndexModel> recipes = await recipeService.GetRecipeForIndexAsync(GetUserId()!, page);

        ViewData["CategoriesDropDown"] = await categoryService.GetDropDownAsync();

        return View(recipes);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View(
            await recipeService.GetRecipeForCreateAsync()
        );
    }

    [HttpPost]
    public async Task<IActionResult> Create(RecipeCreateModel model)
    {
        if (ModelState.IsValid == false)
        {
            model.CategoryDropDown = await categoryService.GetDropDownAsync();
            return View(model);
        }

        ModelResponse response = await recipeService.CreateRecipeAsync(model, GetUserId()!);

        if (response.Status is ResponseStatus.Success) return RedirectToAction(nameof(Index));

        ModelState.AddModelError(string.Empty, response.Message);
        model.CategoryDropDown = await categoryService.GetDropDownAsync();
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        ModelResponse<RecipeDetailsModel?> response = await recipeService.GetRecipeForDetailsAsync(id, GetUserId()!);

        return HandleResponse(response);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        ModelResponse<RecipeEditModel?> response = await recipeService.GetRecipeForEditAsync(id, GetUserId()!);

        return HandleResponse(response);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(RecipeEditModel model)
    {
        string userId = GetUserId()!;

        if (ModelState.IsValid == false)
        {
            ModelResponse<RecipeEditModel?> accessCheck = await recipeService.GetRecipeForEditAsync(model.Id, userId);

            if (accessCheck.Status is ResponseStatus.NotFound) return NotFound();
            if (accessCheck.Status is ResponseStatus.Forbidden) return Forbid();

            ModelState.AddModelError(string.Empty, "Invalid recipe model!");

            model.CategoryDropDown = accessCheck.Value!.CategoryDropDown;
            model.IngredientDropDowns = accessCheck.Value.IngredientDropDowns;
            model.Ingredients = accessCheck.Value.Ingredients;

            return View(model);
        }

        ModelResponse response = await recipeService.EditRecipeAsync(model, userId);

        if (response.Status is ResponseStatus.NotFound) return NotFound();
        if (response.Status is ResponseStatus.Forbidden) return Forbid();

        if (response.Status is ResponseStatus.InvalidOperation)
        {
            model.CategoryDropDown = await categoryService.GetDropDownAsync();
            model.IngredientDropDowns = await ingredientService.GetDropDownAsync();
            model.Ingredients = await recipeIngredientService.GetRecipeIngredientAsync(model.Id);

            ModelState.AddModelError(string.Empty, response.Message);
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        ModelResponse<RecipeDeleteModel?> result = await recipeService.GetRecipeForDeleteAsync(id, GetUserId()!);

        return HandleResponse(result);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteConfirm(int id)
    {
        ModelResponse response = await recipeService.DeleteRecipeAsync(id, GetUserId()!);

        if (response.Status is ResponseStatus.NotFound) return NotFound();
        if (response.Status is ResponseStatus.Forbidden) return Forbid();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Search(string? nameFilter, int? categoryId, int page = 1)
    {
        PaginationResult<RecipeIndexModel> filteredRecipes =
            await recipeService.SearchAsync(page, nameFilter, categoryId, GetUserId()!);

        ViewData["CategoriesDropDown"] = await categoryService.GetDropDownAsync();

        return View(nameof(Index), filteredRecipes);
    }

    [HttpPost]
    public async Task<IActionResult> AddRow(int recipeId, IngredientAddRowModel newIngredient)
    {
        string userId = GetUserId()!;

        if (!ModelState.IsValid)
        {
            ModelState.AddModelError(string.Empty, "Invalid ingredient model!");
            ModelResponse<RecipeEditModel?> editResponse = await recipeService.GetRecipeForEditAsync(recipeId, userId);

            if (editResponse.Status is ResponseStatus.NotFound) return NotFound();
            if (editResponse.Status is ResponseStatus.Forbidden) return Forbid();

            return View(nameof(Edit), editResponse.Value);
        }

        ModelResponse response = await recipeIngredientService.AddRecipeIngredientAsync(recipeId, newIngredient, userId);

        if (response.Status is ResponseStatus.NotFound) return NotFound();
        if (response.Status is ResponseStatus.Forbidden) return Forbid();

        if (response.Status is ResponseStatus.InvalidOperation)
        {
            ModelState.AddModelError(string.Empty, response.Message);

            ModelResponse<RecipeEditModel?> editResponse = await recipeService.GetRecipeForEditAsync(recipeId, userId);

            if (editResponse.Status is ResponseStatus.NotFound) return NotFound();
            if (editResponse.Status is ResponseStatus.Forbidden) return Forbid();

            return View(nameof(Edit), editResponse.Value);
        }

        return RedirectToAction(nameof(Edit), new { id = recipeId });
    }

    [HttpPost]
    public async Task<IActionResult> RemoveRow(int recipeId, int ingredientId)
    {
        ModelResponse response = await recipeIngredientService
            .RemoveRecipeIngredientAsync(recipeId, ingredientId, GetUserId()!);

        if (response.Status is ResponseStatus.NotFound) return NotFound();
        if (response.Status is ResponseStatus.Forbidden) return Forbid();

        return RedirectToAction(nameof(Edit), new { id = recipeId });
    }
}
