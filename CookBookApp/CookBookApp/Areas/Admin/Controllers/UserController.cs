using CookBookApp.Core.Common;
using CookBookApp.Core.Contracts;
using CookBookApp.DTOs.User;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Constants;
using CookBookApp.GCommon.Enums;
using CookBookApp.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CookBookApp.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roles.Administrator)]
public class UserController(IUserService userService) : ApplicationController
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        PaginationResult<UserIndexModel> paginatedUsers = await userService.GetUserForIndexAsync(page);

        return View(paginatedUsers);
    }

    [HttpPost]
    public async Task<IActionResult> Promote(string id)
    {
        ModelResponse result = await userService.PromoteUserAsync(id);

        if (result.Status != ResponseStatus.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);

            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Demote(string id)
    {
        ModelResponse result = await userService.DemoteUserAsync(id, GetUserId()!);

        if (result.Status != ResponseStatus.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);

            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}
