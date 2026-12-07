using CookBookApp.Core.Common;
using CookBookApp.GCommon.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CookBookApp.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public abstract class ApplicationController : Controller
{
    protected string? GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    protected string? GetUserEmail()
    {
        return User.FindFirstValue(ClaimTypes.Email);
    }

    protected bool IsUserAuthenticated
        => User.Identity?.IsAuthenticated ?? false;

    protected IActionResult HandleResponse<T>(ModelResponse<T?> response)
    {
        return response.Status switch
        {
            ResponseStatus.Success => View(response.Value),
            ResponseStatus.NotFound => NotFound(),
            ResponseStatus.Forbidden => Forbid(),
            _ => StatusCode(500)
        };
    }
}
