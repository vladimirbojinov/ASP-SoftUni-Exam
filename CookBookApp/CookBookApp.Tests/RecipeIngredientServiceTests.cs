using CookBookApp.Core.Common;
using CookBookApp.Core.Services;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.GCommon.Enums;
using CookBookApp.Models;
using MockQueryable;
using Moq;

namespace CookBookApp.Tests;

[TestFixture]
public class RecipeIngredientServiceTests
{
    private Mock<IRecipeIngredientRepository> _recipeIngredientRepoMock = null!;
    private Mock<IIngredientRepository> _ingredientRepoMock = null!;
    private Mock<IRecipeRepository> _recipeRepoMock = null!;
    private RecipeIngredientService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _recipeIngredientRepoMock = new Mock<IRecipeIngredientRepository>();
        _ingredientRepoMock = new Mock<IIngredientRepository>();
        _recipeRepoMock = new Mock<IRecipeRepository>();

        _service = new RecipeIngredientService(
            _recipeIngredientRepoMock.Object,
            _ingredientRepoMock.Object,
            _recipeRepoMock.Object);
    }

    #region AddRecipeIngredientAsync

    [Test]
    public async Task AddRecipeIngredientAsync_ReturnsNotFound_WhenRecipeDoesNotExist()
    {
        _recipeRepoMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync((Recipe?)null);

        ModelResponse result = await _service.AddRecipeIngredientAsync(
            1,
            new IngredientAddRowModel { Id = 2, Quantity = 100, MeasurementUnit = MeasurementUnit.Gram },
            "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _recipeIngredientRepoMock.Verify(r => r.AddAsync(It.IsAny<RecipeIngredient>()), Times.Never);
        _recipeIngredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task AddRecipeIngredientAsync_ReturnsForbidden_WhenUserDoesNotOwnRecipe()
    {
        _recipeRepoMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Recipe { Id = 1, CreatedByUserId = "owner-1" });

        ModelResponse result = await _service.AddRecipeIngredientAsync(
            1,
            new IngredientAddRowModel { Id = 2, Quantity = 100, MeasurementUnit = MeasurementUnit.Gram },
            "other-user");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
        _recipeIngredientRepoMock.Verify(r => r.AddAsync(It.IsAny<RecipeIngredient>()), Times.Never);
        _recipeIngredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task AddRecipeIngredientAsync_ReturnsNotFound_WhenIngredientDoesNotExist()
    {
        _recipeRepoMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Recipe { Id = 1, CreatedByUserId = "user-1" });
        _ingredientRepoMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Ingredient?)null);

        ModelResponse result = await _service.AddRecipeIngredientAsync(
            1,
            new IngredientAddRowModel { Id = 99, Quantity = 50, MeasurementUnit = MeasurementUnit.Gram },
            "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _recipeIngredientRepoMock.Verify(r => r.AddAsync(It.IsAny<RecipeIngredient>()), Times.Never);
    }

    [Test]
    public async Task AddRecipeIngredientAsync_ReturnsInvalidOperation_WhenIngredientAlreadyAddedToRecipe()
    {
        _recipeRepoMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Recipe { Id = 1, CreatedByUserId = "user-1" });
        _ingredientRepoMock
            .Setup(r => r.GetByIdAsync(2))
            .ReturnsAsync(new Ingredient { Id = 2, Name = "Salt" });

        IQueryable<RecipeIngredient> existing = new List<RecipeIngredient>
        {
            new() { RecipeId = 1, IngredientId = 2 }
        }.BuildMock();

        _recipeIngredientRepoMock.Setup(r => r.GetAll()).Returns(existing);

        ModelResponse result = await _service.AddRecipeIngredientAsync(
            1,
            new IngredientAddRowModel { Id = 2, Quantity = 1, MeasurementUnit = MeasurementUnit.Teaspoon },
            "user-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.InvalidOperation));
            Assert.That(result.Message, Is.Not.Null.And.Not.Empty);
        }
        _recipeIngredientRepoMock.Verify(r => r.AddAsync(It.IsAny<RecipeIngredient>()), Times.Never);
        _recipeIngredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task AddRecipeIngredientAsync_AddsTrimmedIngredientAndSaves_WhenValid()
    {
        _recipeRepoMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Recipe { Id = 1, CreatedByUserId = "user-1" });
        _ingredientRepoMock
            .Setup(r => r.GetByIdAsync(2))
            .ReturnsAsync(new Ingredient { Id = 2, Name = "Flour" });

        // Same ingredient on a different recipe should NOT count as a duplicate
        IQueryable<RecipeIngredient> existing = new List<RecipeIngredient>
        {
            new() { RecipeId = 99, IngredientId = 2 },
            new() { RecipeId = 1, IngredientId = 5 }
        }.BuildMock();

        _recipeIngredientRepoMock.Setup(r => r.GetAll()).Returns(existing);

        IngredientAddRowModel input = new()
        {
            Id = 2,
            Quantity = 250.5m,
            MeasurementUnit = MeasurementUnit.Gram,
            Note = "  Sifted  "
        };

        ModelResponse result = await _service.AddRecipeIngredientAsync(1, input, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
        _recipeIngredientRepoMock.Verify(r => r.AddAsync(It.Is<RecipeIngredient>(ri =>
            ri.RecipeId == 1 &&
            ri.IngredientId == 2 &&
            ri.Quantity == 250.5m &&
            ri.MeasurementUnit == MeasurementUnit.Gram &&
            ri.Note == "Sifted")), Times.Once);
        _recipeIngredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region GetRecipeIngredientAsync

    [Test]
    public async Task GetRecipeIngredientAsync_ReturnsOnlyTargetRecipeIngredients_OrderedByName()
    {
        IQueryable<RecipeIngredient> data = new List<RecipeIngredient>
        {
            new()
            {
                RecipeId = 1,
                IngredientId = 10,
                Ingredient = new Ingredient { Id = 10, Name = "Sugar" },
                Quantity = 100,
                MeasurementUnit = MeasurementUnit.Gram,
                Note = "Fine"
            },
            new()
            {
                RecipeId = 2,
                IngredientId = 11,
                Ingredient = new Ingredient { Id = 11, Name = "Butter" },
                Quantity = 50,
                MeasurementUnit = MeasurementUnit.Gram,
                Note = null
            },
            new()
            {
                RecipeId = 1,
                IngredientId = 12,
                Ingredient = new Ingredient { Id = 12, Name = "Apple" },
                Quantity = 2,
                MeasurementUnit = MeasurementUnit.None,
                Note = "Diced"
            }
        }.BuildMock();

        _recipeIngredientRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(data);

        IngredientInputModel[] result = await _service.GetRecipeIngredientAsync(1);

        Assert.That(result, Has.Length.EqualTo(2));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result[0].Id, Is.EqualTo(12));
            Assert.That(result[0].Name, Is.EqualTo("Apple"));
            Assert.That(result[0].Quantity, Is.EqualTo(2));
            Assert.That(result[0].Note, Is.EqualTo("Diced"));
            Assert.That(result[1].Id, Is.EqualTo(10));
            Assert.That(result[1].Name, Is.EqualTo("Sugar"));
        }
    }

    [Test]
    public async Task GetRecipeIngredientAsync_ReturnsEmptyArray_WhenRecipeHasNoIngredients()
    {
        _recipeIngredientRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(new List<RecipeIngredient>().BuildMock());

        IngredientInputModel[] result = await _service.GetRecipeIngredientAsync(5);

        Assert.That(result, Is.Empty);
    }

    #endregion

    #region RemoveRecipeIngredientAsync

    [Test]
    public async Task RemoveRecipeIngredientAsync_ReturnsNotFound_WhenRecipeDoesNotExist()
    {
        _recipeRepoMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync((Recipe?)null);

        ModelResponse result = await _service.RemoveRecipeIngredientAsync(1, 2, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _recipeIngredientRepoMock.Verify(r => r.Remove(It.IsAny<RecipeIngredient>()), Times.Never);
    }

    [Test]
    public async Task RemoveRecipeIngredientAsync_ReturnsForbidden_WhenUserDoesNotOwnRecipe()
    {
        _recipeRepoMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Recipe { Id = 1, CreatedByUserId = "owner-1" });

        ModelResponse result = await _service.RemoveRecipeIngredientAsync(1, 2, "other-user");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
        _recipeIngredientRepoMock.Verify(r => r.Remove(It.IsAny<RecipeIngredient>()), Times.Never);
    }

    [Test]
    public async Task RemoveRecipeIngredientAsync_ReturnsNotFound_WhenIngredientDoesNotExist()
    {
        _recipeRepoMock
            .Setup(r => r.GetByIdAsync(1))
            .ReturnsAsync(new Recipe { Id = 1, CreatedByUserId = "user-1" });
        _ingredientRepoMock
            .Setup(r => r.GetByIdAsync(2))
            .ReturnsAsync((Ingredient?)null);

        ModelResponse result = await _service.RemoveRecipeIngredientAsync(1, 2, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _recipeIngredientRepoMock.Verify(r => r.Remove(It.IsAny<RecipeIngredient>()), Times.Never);
    }

    [Test]
    public async Task RemoveRecipeIngredientAsync_ReturnsNotFound_WhenIngredientNotLinkedToRecipe()
    {
        Recipe recipe = new() { Id = 1, CreatedByUserId = "user-1" };
        Ingredient ingredient = new() { Id = 2, Name = "Salt" };

        _recipeRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(recipe);
        _ingredientRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(ingredient);

        IQueryable<RecipeIngredient> empty = new List<RecipeIngredient>().BuildMock();
        _recipeIngredientRepoMock.Setup(r => r.GetAll()).Returns(empty);
        _recipeIngredientRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(empty);

        ModelResponse result = await _service.RemoveRecipeIngredientAsync(1, 2, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _recipeIngredientRepoMock.Verify(r => r.Remove(It.IsAny<RecipeIngredient>()), Times.Never);
    }

    [Test]
    public async Task RemoveRecipeIngredientAsync_RemovesEntityAndSaves_WhenValid()
    {
        Recipe recipe = new() { Id = 1, CreatedByUserId = "user-1" };
        Ingredient ingredient = new() { Id = 2, Name = "Salt" };
        RecipeIngredient target = new()
        {
            RecipeId = 1,
            Recipe = recipe,
            IngredientId = 2,
            Ingredient = ingredient
        };

        _recipeRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(recipe);
        _ingredientRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(ingredient);

        IQueryable<RecipeIngredient> data = new List<RecipeIngredient> { target }.BuildMock();
        _recipeIngredientRepoMock.Setup(r => r.GetAll()).Returns(data);
        _recipeIngredientRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(data);

        ModelResponse result = await _service.RemoveRecipeIngredientAsync(1, 2, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
        _recipeIngredientRepoMock.Verify(r => r.Remove(target), Times.Once);
        _recipeIngredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion
}
