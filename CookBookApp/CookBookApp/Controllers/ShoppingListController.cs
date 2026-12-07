using CookBookApp.Core.Common;
using CookBookApp.Core.Contracts;
using CookBookApp.DTOs.ShoppingList;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Enums;
using Microsoft.AspNetCore.Mvc;

namespace CookBookApp.Web.Controllers;

public class ShoppingListController(IShoppingListService shoppingListService) : ApplicationController
{
}
