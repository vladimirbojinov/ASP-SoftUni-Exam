using CookBookApp.Core.Common;
using CookBookApp.Core.Services;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.ShoppingList;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Enums;
using CookBookApp.Models;
using MockQueryable;
using Moq;
using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;

namespace CookBookApp.Tests;

[TestFixture]
public class ShoppingListServiceTests
{
    private Mock<IShoppingListRepository> _shoppingListRepoMock = null!;
    private Mock<IRecipeIngredientRepository> _recipeIngredientRepoMock = null!;
    private ShoppingListService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _shoppingListRepoMock = new Mock<IShoppingListRepository>();
        _recipeIngredientRepoMock = new Mock<IRecipeIngredientRepository>();

        _service = new ShoppingListService(
            _shoppingListRepoMock.Object,
            _recipeIngredientRepoMock.Object);
    }

    #region GetShoppingListIndexAsync

    [Test]
    public async Task GetShoppingListIndexAsync_FiltersByUserOrdersByIngredientNameAndPaginates()
    {
        int totalUserRows = ShoppingListPageSize + 2;
        List<ShoppingList> data = Enumerable.Range(1, totalUserRows)
            .Reverse()
            .Select(i => new ShoppingList
            {
                Id = i,
                UserId = "user-1",
                IngredientId = i,
                Ingredient = new Ingredient { Id = i, Name = $"Ingredient-{i:D3}" },
                Quantity = i * 10,
                MeasurementUnit = MeasurementUnit.Gram,
                IsChecked = i == 1
            })
            .ToList();

        // Another user's item that must be excluded
        data.Add(new ShoppingList
        {
            Id = 999,
            UserId = "other-user",
            IngredientId = 1,
            Ingredient = new Ingredient { Id = 1, Name = "AAA-OtherUser" },
            Quantity = 5,
            MeasurementUnit = MeasurementUnit.Gram,
            IsChecked = false
        });

        _shoppingListRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(data.BuildMock());

        PaginationResult<ShoppingListIndexModel> page1 =
            await _service.GetShoppingListIndexAsync("user-1", 1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page1.CurrentPage, Is.EqualTo(1));
            Assert.That(page1.TotalPages, Is.EqualTo(2));
            Assert.That(page1.Values, Has.Length.EqualTo(ShoppingListPageSize));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page1.Values[0].Id, Is.EqualTo(1));
            Assert.That(page1.Values[0].IngredientName, Is.EqualTo("Ingredient-001"));
            Assert.That(page1.Values[0].Quantity, Is.EqualTo(10));
            Assert.That(page1.Values[0].MeasurementUnit, Is.EqualTo(MeasurementUnit.Gram));
            Assert.That(page1.Values[0].IsChecked, Is.True);
            Assert.That(page1.Values.Any(v => v.Id == 999), Is.False);
        }
    }

    [Test]
    public async Task GetShoppingListIndexAsync_ReturnsRemainingItemsOnSecondPage()
    {
        int totalUserRows = ShoppingListPageSize + 2;
        List<ShoppingList> data = Enumerable.Range(1, totalUserRows)
            .Select(i => new ShoppingList
            {
                Id = i,
                UserId = "user-1",
                IngredientId = i,
                Ingredient = new Ingredient { Id = i, Name = $"Ingredient-{i:D3}" },
                Quantity = 1,
                MeasurementUnit = MeasurementUnit.None,
                IsChecked = false
            })
            .ToList();

        _shoppingListRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(data.BuildMock());

        PaginationResult<ShoppingListIndexModel> page2 =
            await _service.GetShoppingListIndexAsync("user-1", 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page2.CurrentPage, Is.EqualTo(2));
            Assert.That(page2.Values, Has.Length.EqualTo(2));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page2.Values[0].Id, Is.EqualTo(ShoppingListPageSize + 1));
            Assert.That(page2.Values[1].Id, Is.EqualTo(ShoppingListPageSize + 2));
        }
    }

    [Test]
    public async Task GetShoppingListIndexAsync_ClampsNonPositivePageNumberToOne()
    {
        List<ShoppingList> data = new()
        {
            new()
            {
                Id = 1,
                UserId = "user-1",
                IngredientId = 1,
                Ingredient = new Ingredient { Id = 1, Name = "Salt" },
                Quantity = 1,
                MeasurementUnit = MeasurementUnit.Teaspoon
            }
        };

        _shoppingListRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(data.BuildMock());

        PaginationResult<ShoppingListIndexModel> result =
            await _service.GetShoppingListIndexAsync("user-1", 0);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.CurrentPage, Is.EqualTo(1));
            Assert.That(result.Values, Has.Length.EqualTo(1));
        }
    }

    #endregion

    #region AddFromRecipeAsync

    [Test]
    public async Task AddFromRecipeAsync_DoesNothing_WhenRecipeBelongsToAnotherUser()
    {
        Recipe otherUsersRecipe = new() { Id = 10, CreatedByUserId = "owner-1" };
        List<RecipeIngredient> recipeIngredients = new()
        {
            new()
            {
                RecipeId = 10,
                Recipe = otherUsersRecipe,
                IngredientId = 1,
                Quantity = 200,
                MeasurementUnit = MeasurementUnit.Gram
            }
        };

        _recipeIngredientRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipeIngredients.BuildMock());
        _shoppingListRepoMock
            .Setup(r => r.GetAll())
            .Returns(new List<ShoppingList>().BuildMock());

        await _service.AddFromRecipeAsync("attacker-user", 10);

        _shoppingListRepoMock.Verify(r => r.AddAsync(It.IsAny<ShoppingList>()), Times.Never);
    }

    [Test]
    public async Task AddFromRecipeAsync_AddsNewRowsAndSavesOnce_WhenShoppingListIsEmpty()
    {
        Recipe userRecipe = new() { Id = 5, CreatedByUserId = "user-1" };
        List<RecipeIngredient> recipeIngredients = new()
        {
            new()
            {
                RecipeId = 5,
                Recipe = userRecipe,
                IngredientId = 1,
                Quantity = 250,
                MeasurementUnit = MeasurementUnit.Gram
            },
            new()
            {
                RecipeId = 5,
                Recipe = userRecipe,
                IngredientId = 2,
                Quantity = 300,
                MeasurementUnit = MeasurementUnit.Milliliter
            }
        };

        _recipeIngredientRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipeIngredients.BuildMock());
        _shoppingListRepoMock
            .Setup(r => r.GetAll())
            .Returns(new List<ShoppingList>().BuildMock());

        await _service.AddFromRecipeAsync("user-1", 5);

        _shoppingListRepoMock.Verify(r => r.AddAsync(It.Is<ShoppingList>(sl =>
            sl.UserId == "user-1" &&
            sl.IngredientId == 1 &&
            sl.Quantity == 250 &&
            sl.MeasurementUnit == MeasurementUnit.Gram &&
            sl.IsChecked == false)), Times.Once);

        _shoppingListRepoMock.Verify(r => r.AddAsync(It.Is<ShoppingList>(sl =>
            sl.UserId == "user-1" &&
            sl.IngredientId == 2 &&
            sl.Quantity == 300 &&
            sl.MeasurementUnit == MeasurementUnit.Milliliter &&
            sl.IsChecked == false)), Times.Once);

        _shoppingListRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task AddFromRecipeAsync_MergesQuantity_WhenMatchingUncheckedRowExists()
    {
        Recipe userRecipe = new() { Id = 5, CreatedByUserId = "user-1" };
        List<RecipeIngredient> recipeIngredients = new()
        {
            new()
            {
                RecipeId = 5,
                Recipe = userRecipe,
                IngredientId = 1,
                Quantity = 300,
                MeasurementUnit = MeasurementUnit.Gram
            }
        };

        ShoppingList existingUnchecked = new()
        {
            Id = 10,
            UserId = "user-1",
            IngredientId = 1,
            Quantity = 200,
            MeasurementUnit = MeasurementUnit.Gram,
            IsChecked = false
        };

        _recipeIngredientRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipeIngredients.BuildMock());
        _shoppingListRepoMock
            .Setup(r => r.GetAll())
            .Returns(new List<ShoppingList> { existingUnchecked }.BuildMock());

        await _service.AddFromRecipeAsync("user-1", 5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(existingUnchecked.Quantity, Is.EqualTo(500));
            Assert.That(existingUnchecked.IsChecked, Is.False);
        }

        _shoppingListRepoMock.Verify(r => r.AddAsync(It.IsAny<ShoppingList>()), Times.Never);
        _shoppingListRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task AddFromRecipeAsync_AddsSeparateNewRow_WhenMatchingRowIsAlreadyChecked()
    {
        Recipe userRecipe = new() { Id = 5, CreatedByUserId = "user-1" };
        List<RecipeIngredient> recipeIngredients = new()
        {
            new()
            {
                RecipeId = 5,
                Recipe = userRecipe,
                IngredientId = 1,
                Quantity = 300,
                MeasurementUnit = MeasurementUnit.Gram
            }
        };

        // Already bought at Shop A
        ShoppingList alreadyBoughtRow = new()
        {
            Id = 10,
            UserId = "user-1",
            IngredientId = 1,
            Quantity = 200,
            MeasurementUnit = MeasurementUnit.Gram,
            IsChecked = true
        };

        _recipeIngredientRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipeIngredients.BuildMock());
        _shoppingListRepoMock
            .Setup(r => r.GetAll())
            .Returns(new List<ShoppingList> { alreadyBoughtRow }.BuildMock());

        await _service.AddFromRecipeAsync("user-1", 5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(alreadyBoughtRow.Quantity, Is.EqualTo(200));
            Assert.That(alreadyBoughtRow.IsChecked, Is.True);
        }

        _shoppingListRepoMock.Verify(r => r.AddAsync(It.Is<ShoppingList>(sl =>
            sl.UserId == "user-1" &&
            sl.IngredientId == 1 &&
            sl.Quantity == 300 &&
            sl.MeasurementUnit == MeasurementUnit.Gram &&
            sl.IsChecked == false)), Times.Once);
        _shoppingListRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task AddFromRecipeAsync_AddsSeparateNewRow_WhenMeasurementUnitDiffers()
    {
        Recipe userRecipe = new() { Id = 5, CreatedByUserId = "user-1" };
        List<RecipeIngredient> recipeIngredients = new()
        {
            new()
            {
                RecipeId = 5,
                Recipe = userRecipe,
                IngredientId = 1,
                Quantity = 2,
                MeasurementUnit = MeasurementUnit.Tablespoon
            }
        };

        ShoppingList existingGramsRow = new()
        {
            Id = 10,
            UserId = "user-1",
            IngredientId = 1,
            Quantity = 100,
            MeasurementUnit = MeasurementUnit.Gram,
            IsChecked = false
        };

        _recipeIngredientRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipeIngredients.BuildMock());
        _shoppingListRepoMock
            .Setup(r => r.GetAll())
            .Returns(new List<ShoppingList> { existingGramsRow }.BuildMock());

        await _service.AddFromRecipeAsync("user-1", 5);

        Assert.That(existingGramsRow.Quantity, Is.EqualTo(100));
        _shoppingListRepoMock.Verify(r => r.AddAsync(It.Is<ShoppingList>(sl =>
            sl.IngredientId == 1 &&
            sl.Quantity == 2 &&
            sl.MeasurementUnit == MeasurementUnit.Tablespoon)), Times.Once);
    }

    #endregion

    #region RemoveAsync

    [Test]
    public async Task RemoveAsync_ReturnsNotFound_WhenRowDoesNotExistOrBelongsToAnotherUser()
    {
        List<ShoppingList> data = new()
        {
            new() { Id = 1, UserId = "other-user", IngredientId = 1, Quantity = 1 }
        };

        _shoppingListRepoMock.Setup(r => r.GetAll()).Returns(data.BuildMock());
        _shoppingListRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(data.BuildMock());

        ModelResponse result = await _service.RemoveAsync("user-1", 1);

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _shoppingListRepoMock.Verify(r => r.Remove(It.IsAny<ShoppingList>()), Times.Never);
        _shoppingListRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task RemoveAsync_RemovesRowAndSaves_WhenOwnedByUser()
    {
        ShoppingList target = new() { Id = 1, UserId = "user-1", IngredientId = 1, Quantity = 1 };
        List<ShoppingList> data = new() { target };

        _shoppingListRepoMock.Setup(r => r.GetAll()).Returns(data.BuildMock());
        _shoppingListRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(data.BuildMock());

        ModelResponse result = await _service.RemoveAsync("user-1", 1);

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
        _shoppingListRepoMock.Verify(r => r.Remove(target), Times.Once);
        _shoppingListRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region ToggleCheckedAsync

    [Test]
    public async Task ToggleCheckedAsync_ReturnsNotFound_WhenRowDoesNotExistOrBelongsToAnotherUser()
    {
        List<ShoppingList> data = new()
        {
            new() { Id = 1, UserId = "other-user", IsChecked = false }
        };

        _shoppingListRepoMock.Setup(r => r.GetAll()).Returns(data.BuildMock());

        ModelResponse result = await _service.ToggleCheckedAsync("user-1", 1);

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _shoppingListRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task ToggleCheckedAsync_FlipsIsCheckedFromFalseToTrueAndSaves()
    {
        ShoppingList target = new() { Id = 1, UserId = "user-1", IsChecked = false };
        _shoppingListRepoMock
            .Setup(r => r.GetAll())
            .Returns(new List<ShoppingList> { target }.BuildMock());

        ModelResponse result = await _service.ToggleCheckedAsync("user-1", 1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(target.IsChecked, Is.True);
        }

        _shoppingListRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task ToggleCheckedAsync_FlipsIsCheckedFromTrueToFalseAndSaves()
    {
        ShoppingList target = new() { Id = 1, UserId = "user-1", IsChecked = true };
        _shoppingListRepoMock
            .Setup(r => r.GetAll())
            .Returns(new List<ShoppingList> { target }.BuildMock());

        ModelResponse result = await _service.ToggleCheckedAsync("user-1", 1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(target.IsChecked, Is.False);
        }
        _shoppingListRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region RemoveCheckedAsync & ClearAllAsync

    [Test]
    public async Task RemoveCheckedAsync_RemovesOnlyCurrentUsersCheckedRows()
    {
        ShoppingList userChecked = new() { Id = 1, UserId = "user-1", IsChecked = true };
        ShoppingList userUnchecked = new() { Id = 2, UserId = "user-1", IsChecked = false };
        ShoppingList otherUserChecked = new() { Id = 3, UserId = "other-user", IsChecked = true };

        List<ShoppingList> data = new() { userChecked, userUnchecked, otherUserChecked };

        _shoppingListRepoMock.Setup(r => r.GetAll()).Returns(data.BuildMock());

        await _service.RemoveCheckedAsync("user-1");

        Assert.That(data, Has.Count.EqualTo(2));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(data.Any(x => x.Id == 1), Is.False);
            Assert.That(data.Any(x => x.Id == 2), Is.True);
            Assert.That(data.Any(x => x.Id == 3), Is.True);
        }
    }

    [Test]
    public async Task ClearAllAsync_RemovesAllRowsForCurrentUserOnly()
    {
        ShoppingList userRow1 = new() { Id = 1, UserId = "user-1", IsChecked = true };
        ShoppingList userRow2 = new() { Id = 2, UserId = "user-1", IsChecked = false };
        ShoppingList otherUserRow = new() { Id = 3, UserId = "other-user", IsChecked = false };

        List<ShoppingList> data = new() { userRow1, userRow2, otherUserRow };

        _shoppingListRepoMock.Setup(r => r.GetAll()).Returns(data.BuildMock());

        await _service.ClearAllAsync("user-1");

        Assert.That(data, Has.Count.EqualTo(1));
        Assert.That(data.Single().Id, Is.EqualTo(3));
    }

    #endregion
}
