using CookBookApp.Core.Common;
using CookBookApp.Core.Services;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Category;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.DTOs.Recipe;
using CookBookApp.GCommon.Common;
using CookBookApp.GCommon.Enums;
using CookBookApp.Models;
using MockQueryable;
using Moq;
using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;
using static Microsoft.ApplicationInsights.MetricDimensionNames.TelemetryContext;

namespace CookBookApp.Tests;

[TestFixture]
public class RecipeServiceTests
{
    private Mock<IRecipeRepository> _recipeRepoMock = null!;
    private Mock<ICategoryRepository> _categoryRepoMock = null!;
    private Mock<IIngredientRepository> _ingredientRepoMock = null!;
    private RecipeService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _recipeRepoMock = new Mock<IRecipeRepository>();
        _categoryRepoMock = new Mock<ICategoryRepository>();
        _ingredientRepoMock = new Mock<IIngredientRepository>();

        _service = new RecipeService(
            _recipeRepoMock.Object,
            _categoryRepoMock.Object,
            _ingredientRepoMock.Object);
    }

    #region GetRecipeForIndexAsync

    [Test]
    public async Task GetRecipeForIndexAsync_FiltersByUserPaginatesAndMapsFields()
    {
        int totalUserRecipes = RecipePageSize + 2;
        Category category = new() { Id = 1, Name = "Dinner" };

        List<Recipe> recipes = Enumerable.Range(1, totalUserRecipes)
            .Select(i => new Recipe
            {
                Id = i,
                Name = $"Recipe-{i:D3}",
                ImageUrl = $"https://example.com/{i}.jpg",
                PrepTime = 10 + i,
                CookTime = 20 + i,
                Servings = 4,
                CategoryId = 1,
                Category = category,
                CreatedByUserId = "user-1",
                RecipesIngredients = new List<RecipeIngredient>
                {
                    new() { RecipeId = i, IngredientId = 1 },
                    new() { RecipeId = i, IngredientId = 2 },
                    new() { RecipeId = i, IngredientId = 3 }
                }
            })
            .ToList();

        // Another user's recipe that must be excluded
        recipes.Add(new Recipe
        {
            Id = 999,
            Name = "AAA-OtherUsersRecipe",
            CategoryId = 1,
            Category = category,
            CreatedByUserId = "other-user",
            RecipesIngredients = new List<RecipeIngredient>()
        });

        _recipeRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipes.BuildMock());

        PaginationResult<RecipeIndexModel> page1 =
            await _service.GetRecipeForIndexAsync("user-1", 1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page1.CurrentPage, Is.EqualTo(1));
            Assert.That(page1.TotalPages, Is.EqualTo(2));
            Assert.That(page1.Values, Has.Length.EqualTo(RecipePageSize));
        }

        Assert.That(page1.Values.Any(r => r.Id == 999), Is.False);

        RecipeIndexModel first = page1.Values[0];
        Recipe source = recipes.Single(r => r.Id == first.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Name, Is.EqualTo(source.Name));
            Assert.That(first.ImageUrl, Is.EqualTo(source.ImageUrl));
            Assert.That(first.PrepTime, Is.EqualTo(source.PrepTime));
            Assert.That(first.CookTime, Is.EqualTo(source.CookTime));
            Assert.That(first.Servings, Is.EqualTo(4));
            Assert.That(first.IngredientCount, Is.EqualTo(3));
            Assert.That(first.CategoryName, Is.EqualTo("Dinner"));
        }
    }

    [Test]
    public async Task GetRecipeForIndexAsync_ReturnsRemainingItemsOnSecondPage()
    {
        int totalUserRecipes = RecipePageSize + 2;
        Category category = new() { Id = 1, Name = "Dinner" };

        List<Recipe> recipes = Enumerable.Range(1, totalUserRecipes)
            .Select(i => new Recipe
            {
                Id = i,
                Name = $"Recipe-{i:D3}",
                CategoryId = 1,
                Category = category,
                CreatedByUserId = "user-1",
                RecipesIngredients = new List<RecipeIngredient>()
            })
            .ToList();

        _recipeRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipes.BuildMock());

        PaginationResult<RecipeIndexModel> page2 =
            await _service.GetRecipeForIndexAsync("user-1", 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page2.CurrentPage, Is.EqualTo(2));
            Assert.That(page2.Values, Has.Length.EqualTo(2));
        }
    }

    [Test]
    public async Task GetRecipeForIndexAsync_ClampsNonPositivePageNumberToOne()
    {
        Category category = new() { Id = 1, Name = "Dinner" };
        List<Recipe> recipes = new()
        {
            new()
            {
                Id = 1,
                Name = "Pasta",
                CategoryId = 1,
                Category = category,
                CreatedByUserId = "user-1",
                RecipesIngredients = new List<RecipeIngredient>()
            }
        };

        _recipeRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipes.BuildMock());

        PaginationResult<RecipeIndexModel> result =
            await _service.GetRecipeForIndexAsync("user-1", -1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.CurrentPage, Is.EqualTo(1));
            Assert.That(result.Values, Has.Length.EqualTo(1));
        }
    }

    #endregion

    #region SearchAsync

    [Test]
    public async Task SearchAsync_FiltersByUserNameAndCategory()
    {
        Category soups = new() { Id = 1, Name = "Soups" };
        Category desserts = new() { Id = 2, Name = "Desserts" };

        List<Recipe> recipes = new()
        {
            new()
            {
                Id = 1,
                Name = "Tomato Soup",
                CategoryId = 1,
                Category = soups,
                CreatedByUserId = "user-1",
                RecipesIngredients = new List<RecipeIngredient>()
            },
            new()
            {
                Id = 2,
                Name = "Chicken Soup",
                CategoryId = 1,
                Category = soups,
                CreatedByUserId = "user-1",
                RecipesIngredients = new List<RecipeIngredient>()
            },
            new()
            {
                Id = 3,
                Name = "Tomato Tart",
                CategoryId = 2,
                Category = desserts,
                CreatedByUserId = "user-1",
                RecipesIngredients = new List<RecipeIngredient>()
            },
            new()
            {
                Id = 4,
                Name = "Tomato Soup",
                CategoryId = 1,
                Category = soups,
                CreatedByUserId = "other-user",
                RecipesIngredients = new List<RecipeIngredient>()
            }
        };

        _recipeRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipes.BuildMock());

        PaginationResult<RecipeIndexModel> result =
            await _service.SearchAsync(1, "  tomato  ", 1, "user-1");

        Assert.That(result.Values, Has.Length.EqualTo(1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Values[0].Id, Is.EqualTo(1));
            Assert.That(result.Values[0].Name, Is.EqualTo("Tomato Soup"));
        }
    }

    [Test]
    public async Task SearchAsync_ReturnsAllUserRecipes_WhenFiltersAreEmptyOrNull()
    {
        Category category = new() { Id = 1, Name = "Dinner" };
        List<Recipe> recipes = new()
        {
            new()
            {
                Id = 1,
                Name = "Pasta",
                CategoryId = 1,
                Category = category,
                CreatedByUserId = "user-1",
                RecipesIngredients = new List<RecipeIngredient>()
            },
            new()
            {
                Id = 2,
                Name = "Steak",
                CategoryId = 1,
                Category = category,
                CreatedByUserId = "user-1",
                RecipesIngredients = new List<RecipeIngredient>()
            },
            new()
            {
                Id = 3,
                Name = "Salad",
                CategoryId = 1,
                Category = category,
                CreatedByUserId = "other-user",
                RecipesIngredients = new List<RecipeIngredient>()
            }
        };

        _recipeRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipes.BuildMock());

        PaginationResult<RecipeIndexModel> result =
            await _service.SearchAsync(1, "   ", null, "user-1");

        Assert.That(result.Values, Has.Length.EqualTo(2));
        Assert.That(result.Values.Any(r => r.Id == 3), Is.False);
    }

    [Test]
    public async Task SearchAsync_ClampsNonPositivePageNumberToOne()
    {
        Category category = new() { Id = 1, Name = "Dinner" };
        List<Recipe> recipes = new()
        {
            new()
            {
                Id = 1,
                Name = "Pasta",
                CategoryId = 1,
                Category = category,
                CreatedByUserId = "user-1",
                RecipesIngredients = new List<RecipeIngredient>()
            }
        };

        _recipeRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(recipes.BuildMock());

        PaginationResult<RecipeIndexModel> result =
            await _service.SearchAsync(0, null, null, "user-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.CurrentPage, Is.EqualTo(1));
            Assert.That(result.Values, Has.Length.EqualTo(1));
        }
    }

    #endregion

    #region GetRecipeForDetailsAsync

    [Test]
    public async Task GetRecipeForDetailsAsync_ReturnsNotFound_WhenRecipeDoesNotExist()
    {
        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(99)).ReturnsAsync((Recipe?)null);
        _recipeRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(new List<Recipe>().BuildMock());

        ModelResponse<RecipeDetailsModel?> result =
            await _service.GetRecipeForDetailsAsync(99, "user-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
            Assert.That(result.Value, Is.Null);
        }
    }

    [Test]
    public async Task GetRecipeForDetailsAsync_ReturnsForbidden_WhenRecipeBelongsToAnotherUser()
    {
        Recipe recipe = new()
        {
            Id = 5,
            Name = "Secret Sauce",
            CreatedByUserId = "owner-user",
            Category = new Category { Id = 1, Name = "Sauces" },
            RecipesIngredients = new List<RecipeIngredient>()
        };

        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(recipe);
        _recipeRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(new List<Recipe> { recipe }.BuildMock());

        ModelResponse<RecipeDetailsModel?> result =
            await _service.GetRecipeForDetailsAsync(5, "other-user");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
            Assert.That(result.Value, Is.Null);
        }
    }

    [Test]
    public async Task GetRecipeForDetailsAsync_ReturnsMappedDetailsWithTotalTimeAndIngredients_WhenOwnedByUser()
    {
        Recipe recipe = new()
        {
            Id = 5,
            Name = "Pancakes",
            ImageUrl = "https://example.com/pancakes.jpg",
            Instructions = "Mix and fry.",
            PrepTime = 10,
            CookTime = 15,
            Servings = 4,
            CreatedByUserId = "user-1",
            CategoryId = 2,
            Category = new Category { Id = 2, Name = "Breakfast" },
            RecipesIngredients = new List<RecipeIngredient>
            {
                new()
                {
                    RecipeId = 5,
                    IngredientId = 10,
                    Ingredient = new Ingredient { Id = 10, Name = "Flour" },
                    Quantity = 250m,
                    MeasurementUnit = MeasurementUnit.Gram,
                    Note = "Sifted"
                }
            }
        };

        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(recipe);
        _recipeRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(new List<Recipe> { recipe }.BuildMock());

        ModelResponse<RecipeDetailsModel?> result =
            await _service.GetRecipeForDetailsAsync(5, "user-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(result.Value, Is.Not.Null);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value!.Id, Is.EqualTo(5));
            Assert.That(result.Value.Name, Is.EqualTo("Pancakes"));
            Assert.That(result.Value.CategoryName, Is.EqualTo("Breakfast"));
            Assert.That(result.Value.TotalTime, Is.EqualTo(25));
            Assert.That(result.Value.Servings, Is.EqualTo(4));
            Assert.That(result.Value.Ingredients, Has.Length.EqualTo(1));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value.Ingredients[0].Name, Is.EqualTo("Flour"));
            Assert.That(result.Value.Ingredients[0].Note, Is.EqualTo("Sifted"));
        }
    }

    #endregion

    #region GetRecipeForCreateAsync & CreateRecipeAsync

    [Test]
    public async Task GetRecipeForCreateAsync_PopulatesCategoryDropDown()
    {
        CategoryDropDownModel[] categories = [new(), new()];
        _categoryRepoMock.Setup(r => r.GetDropDownAsync()).ReturnsAsync(categories);

        RecipeCreateModel result = await _service.GetRecipeForCreateAsync();

        Assert.That(result, Is.Not.Null);
        Assert.That(result.CategoryDropDown, Is.SameAs(categories));
    }

    [Test]
    public async Task CreateRecipeAsync_DoesNotSucceed_WhenCategoryDoesNotExist()
    {
        _categoryRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Category?)null);
        _categoryRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(new List<Category>().BuildMock());

        RecipeCreateModel model = new()
        {
            Name = "Omelette",
            Instructions = "Whisk eggs and cook.",
            PrepTime = 5,
            CookTime = 5,
            Servings = 1,
            CategoryId = 999
        };

        ModelResponse result = await _service.CreateRecipeAsync(model, "user-1");

        Assert.That(result.Status, Is.Not.EqualTo(ResponseStatus.Success));
        _recipeRepoMock.Verify(r => r.AddAsync(It.IsAny<Recipe>()), Times.Never);
        _recipeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task CreateRecipeAsync_AddsRecipeWithOwnerAndSaves_WhenValid()
    {
        Category category = new() { Id = 1, Name = "Breakfast" };
        _categoryRepoMock.Setup(r => r.ExistsByIdAsync(1)).ReturnsAsync(true);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(category);
        _categoryRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(new List<Category> { category }.BuildMock());

        RecipeCreateModel model = new()
        {
            Name = "  Omelette  ",
            Instructions = "  Whisk eggs and cook.  ",
            PrepTime = 5,
            CookTime = 5,
            Servings = 2,
            ImageUrl = "https://example.com/omelette.jpg",
            CategoryId = 1
        };

        ModelResponse result = await _service.CreateRecipeAsync(model, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
        _recipeRepoMock.Verify(r => r.AddAsync(It.Is<Recipe>(rec =>
            rec.Name == "Omelette" &&
            rec.Instructions == "Whisk eggs and cook." &&
            rec.PrepTime == 5 &&
            rec.CookTime == 5 &&
            rec.Servings == 2 &&
            rec.CategoryId == 1 &&
            rec.CreatedByUserId == "user-1")), Times.Once);
        _recipeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region GetRecipeForEditAsync & EditRecipeAsync

    [Test]
    public async Task GetRecipeForEditAsync_ReturnsNotFound_WhenRecipeDoesNotExist()
    {
        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(99)).ReturnsAsync((Recipe?)null);
        _recipeRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(new List<Recipe>().BuildMock());

        ModelResponse<RecipeEditModel?> result =
            await _service.GetRecipeForEditAsync(99, "user-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
            Assert.That(result.Value, Is.Null);
        }
    }

    [Test]
    public async Task GetRecipeForEditAsync_ReturnsForbidden_WhenRecipeBelongsToAnotherUser()
    {
        Recipe recipe = new()
        {
            Id = 5,
            Name = "Steak",
            CreatedByUserId = "owner-user",
            RecipesIngredients = new List<RecipeIngredient>()
        };

        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(recipe);
        _recipeRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(new List<Recipe> { recipe }.BuildMock());

        ModelResponse<RecipeEditModel?> result =
            await _service.GetRecipeForEditAsync(5, "other-user");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
            Assert.That(result.Value, Is.Null);
        }
    }

    [Test]
    public async Task GetRecipeForEditAsync_ReturnsMappedModelWithDropDownsAndIngredients_WhenOwnedByUser()
    {
        CategoryDropDownModel[] categories = [new()];
        IngredientDropDownModel[] ingredients = [new()];

        _categoryRepoMock.Setup(r => r.GetDropDownAsync()).ReturnsAsync(categories);
        _ingredientRepoMock.Setup(r => r.GetDropDownAsync()).ReturnsAsync(ingredients);

        Recipe recipe = new()
        {
            Id = 5,
            Name = "Toast",
            Instructions = "Toast bread.",
            PrepTime = 1,
            CookTime = 2,
            Servings = 1,
            ImageUrl = "https://example.com/toast.jpg",
            CategoryId = 3,
            CreatedByUserId = "user-1",
            RecipesIngredients = new List<RecipeIngredient>
            {
                new()
                {
                    RecipeId = 5,
                    IngredientId = 7,
                    Ingredient = new Ingredient { Id = 7, Name = "Bread" },
                    Quantity = 2,
                    MeasurementUnit = MeasurementUnit.None,
                    Note = "Whole grain"
                }
            }
        };

        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(recipe);
        _recipeRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(new List<Recipe> { recipe }.BuildMock());

        ModelResponse<RecipeEditModel?> result =
            await _service.GetRecipeForEditAsync(5, "user-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(result.Value, Is.Not.Null);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value!.Id, Is.EqualTo(5));
            Assert.That(result.Value.Name, Is.EqualTo("Toast"));
            Assert.That(result.Value.CategoryId, Is.EqualTo(3));
            Assert.That(result.Value.CategoryDropDown, Is.SameAs(categories));
            Assert.That(result.Value.IngredientDropDowns, Is.SameAs(ingredients));
            Assert.That(result.Value.Ingredients, Has.Length.EqualTo(1));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value.Ingredients[0].Id, Is.EqualTo(7));
            Assert.That(result.Value.Ingredients[0].Name, Is.EqualTo("Bread"));
            Assert.That(result.Value.Ingredients[0].Quantity, Is.EqualTo(2));
            Assert.That(result.Value.Ingredients[0].MeasurementUnit, Is.EqualTo(MeasurementUnit.None));
            Assert.That(result.Value.Ingredients[0].Note, Is.EqualTo("Whole grain"));
        }
    }

    [Test]
    public async Task EditRecipeAsync_ReturnsNotFound_WhenRecipeDoesNotExist()
    {
        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(99)).ReturnsAsync((Recipe?)null);
        _recipeRepoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Recipe?)null);

        RecipeEditModel model = new()
        {
            Id = 99,
            Name = "Updated",
            Instructions = "Updated instructions.",
            CategoryId = 1
        };

        ModelResponse result = await _service.EditRecipeAsync(model, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _recipeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task EditRecipeAsync_ReturnsForbidden_WhenRecipeBelongsToAnotherUser()
    {
        Recipe existing = new()
        {
            Id = 5,
            Name = "Original",
            CreatedByUserId = "owner-user",
            RecipesIngredients = new List<RecipeIngredient>()
        };

        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(existing);
        _recipeRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);

        RecipeEditModel model = new()
        {
            Id = 5,
            Name = "Hacked",
            Instructions = "Hacked instructions.",
            CategoryId = 1
        };

        ModelResponse result = await _service.EditRecipeAsync(model, "attacker-user");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
            Assert.That(existing.Name, Is.EqualTo("Original"));
        }

        _recipeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task EditRecipeAsync_UpdatesRecipeFieldsAndSaves_WhenOwnedByUser()
    {
        Category newCategory = new() { Id = 2, Name = "Lunch" };
        _categoryRepoMock.Setup(r => r.ExistsByIdAsync(2)).ReturnsAsync(true);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(newCategory);
        _categoryRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(new List<Category> { newCategory }.BuildMock());

        RecipeIngredient existingIngredient = new()
        {
            RecipeId = 5,
            IngredientId = 7,
            Quantity = 1,
            MeasurementUnit = MeasurementUnit.None,
            Note = "Original note"
        };

        Recipe existing = new()
        {
            Id = 5,
            Name = "Old Name",
            Instructions = "Old instructions.",
            PrepTime = 5,
            CookTime = 10,
            Servings = 2,
            CategoryId = 1,
            CreatedByUserId = "user-1",
            RecipesIngredients = new List<RecipeIngredient> { existingIngredient }
        };

        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(existing);
        _recipeRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);

        RecipeEditModel model = new()
        {
            Id = 5,
            Name = "  New Name  ",
            Instructions = "  New instructions.  ",
            PrepTime = 15,
            CookTime = 25,
            Servings = 4,
            ImageUrl = "https://example.com/new.jpg",
            CategoryId = 2
        };

        ModelResponse result = await _service.EditRecipeAsync(model, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
        Assert.That(existing.Name, Is.EqualTo("New Name"));
        Assert.That(existing.Instructions, Is.EqualTo("New instructions."));
        Assert.That(existing.PrepTime, Is.EqualTo(15));
        Assert.That(existing.CookTime, Is.EqualTo(25));
        Assert.That(existing.Servings, Is.EqualTo(4));
        Assert.That(existing.ImageUrl, Is.EqualTo("https://example.com/new.jpg"));
        Assert.That(existing.CategoryId, Is.EqualTo(2));
        Assert.That(existing.RecipesIngredients, Has.Count.EqualTo(1));
        Assert.That(existingIngredient.Quantity, Is.EqualTo(1));
        Assert.That(existingIngredient.Note, Is.EqualTo("Original note"));
        _recipeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region GetRecipeForDeleteAsync & DeleteRecipeAsync

    [Test]
    public async Task GetRecipeForDeleteAsync_ReturnsNotFound_WhenRecipeDoesNotExist()
    {
        _recipeRepoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Recipe?)null);
        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(99)).ReturnsAsync((Recipe?)null);

        ModelResponse<RecipeDeleteModel?> result =
            await _service.GetRecipeForDeleteAsync(99, "user-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
            Assert.That(result.Value, Is.Null);
        }
    }

    [Test]
    public async Task GetRecipeForDeleteAsync_ReturnsForbidden_WhenRecipeBelongsToAnotherUser()
    {
        Recipe recipe = new() { Id = 5, Name = "Cake", CreatedByUserId = "owner-user" };

        _recipeRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(recipe);
        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(recipe);

        ModelResponse<RecipeDeleteModel?> result =
            await _service.GetRecipeForDeleteAsync(5, "other-user");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
            Assert.That(result.Value, Is.Null);
        }
    }

    [Test]
    public async Task GetRecipeForDeleteAsync_ReturnsMappedModel_WhenOwnedByUser()
    {
        Recipe recipe = new() { Id = 5, Name = "Cake", CreatedByUserId = "user-1" };

        _recipeRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(recipe);
        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(recipe);

        ModelResponse<RecipeDeleteModel?> result =
            await _service.GetRecipeForDeleteAsync(5, "user-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
            Assert.That(result.Value, Is.Not.Null);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value!.Id, Is.EqualTo(5));
            Assert.That(result.Value.Name, Is.EqualTo("Cake"));
        }
    }

    [Test]
    public async Task DeleteRecipeAsync_ReturnsNotFound_WhenRecipeDoesNotExist()
    {
        _recipeRepoMock.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Recipe?)null);
        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(99)).ReturnsAsync((Recipe?)null);

        ModelResponse result = await _service.DeleteRecipeAsync(99, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.NotFound));
        _recipeRepoMock.Verify(r => r.Remove(It.IsAny<Recipe>()), Times.Never);
        _recipeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task DeleteRecipeAsync_ReturnsForbidden_WhenRecipeBelongsToAnotherUser()
    {
        Recipe recipe = new() { Id = 5, Name = "Cake", CreatedByUserId = "owner-user" };

        _recipeRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(recipe);
        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(recipe);

        ModelResponse result = await _service.DeleteRecipeAsync(5, "attacker-user");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Forbidden));
        _recipeRepoMock.Verify(r => r.Remove(It.IsAny<Recipe>()), Times.Never);
        _recipeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task DeleteRecipeAsync_RemovesRecipeAndSaves_WhenOwnedByUser()
    {
        Recipe recipe = new() { Id = 5, Name = "Cake", CreatedByUserId = "user-1" };

        _recipeRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(recipe);
        _recipeRepoMock.Setup(r => r.GetFullRecipeAsync(5)).ReturnsAsync(recipe);

        ModelResponse result = await _service.DeleteRecipeAsync(5, "user-1");

        Assert.That(result.Status, Is.EqualTo(ResponseStatus.Success));
        _recipeRepoMock.Verify(r => r.Remove(recipe), Times.Once);
        _recipeRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion
}
