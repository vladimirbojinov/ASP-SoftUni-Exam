using CookBookApp.Core.Contracts;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Constants;
using CookBookApp.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CookBookApp.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Administrator)]
public class IngredientController(IIngredientService ingredientService) : ApplicationController
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        PaginationResult<IngredientIndexModel> paginationResult = await ingredientService.GetIngredientForIndexAsync(page);

        return View(paginationResult);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        IngredientCreateModel model = await ingredientService.GetIngredientForCreateAsync();

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(IngredientCreateModel model)
    {
        try
        {
            await ingredientService.CreateIngredientAsync(model);
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            IngredientEditModel model = await ingredientService.GetIngredientForEditAsync(id);
            return View(model);
        }
        catch (ArgumentException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    public async Task<IActionResult> Edit(IngredientEditModel model)
    {
        if (!ModelState.IsValid)
        {
            ModelState.AddModelError(string.Empty, "Invalid ingredient data!");
            return View(model);
        }

        try
        {
            await ingredientService.EditIngredientAsync(model);
        }
        catch (ArgumentException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            IngredientDeleteModel model = await ingredientService.GetIngredientForDeleteAsync(id);
            return View(model);
        }
        catch (ArgumentException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    public async Task<IActionResult> DeleteConfirm(int id)
    {
        try
        {
            await ingredientService.DeleteIngredientAsync(id);
            return RedirectToAction(nameof(Index));
        }
        catch (ArgumentException)
        {
            return NotFound();
        }
    }
}
