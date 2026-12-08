using CookBookApp.Core.Services;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Ingredient;
using CookBookApp.GCommon.Common;
using CookBookApp.Models;
using MockQueryable;
using Moq;
using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;

namespace CookBookApp.Tests;

[TestFixture]
public class IngredientServiceTests
{
    private Mock<IIngredientRepository> _ingredientRepoMock = null!;
    private IngredientService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _ingredientRepoMock = new Mock<IIngredientRepository>();
        _service = new IngredientService(_ingredientRepoMock.Object);
    }

    #region CreateIngredientAsync

    [Test]
    public void CreateIngredientAsync_ThrowsInvalidOperation_WhenNameAlreadyExists()
    {
        _ingredientRepoMock
            .Setup(r => r.ExistsByNameAsync("Salt"))
            .ReturnsAsync(true);

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.CreateIngredientAsync(new IngredientCreateModel { Name = "  Salt  " }));

        _ingredientRepoMock.Verify(r => r.AddAsync(It.IsAny<Ingredient>()), Times.Never);
        _ingredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task CreateIngredientAsync_AddsTrimmedIngredientAndSaves_WhenValid()
    {
        _ingredientRepoMock
            .Setup(r => r.ExistsByNameAsync("Paprika"))
            .ReturnsAsync(false);

        await _service.CreateIngredientAsync(new IngredientCreateModel { Name = "  Paprika  " });

        _ingredientRepoMock.Verify(
            r => r.AddAsync(It.Is<Ingredient>(i => i.Name == "Paprika")),
            Times.Once);
        _ingredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region DeleteIngredientAsync

    [Test]
    public void DeleteIngredientAsync_ThrowsArgumentException_WhenNotFound()
    {
        _ingredientRepoMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Ingredient?)null);

        Assert.ThrowsAsync<ArgumentException>(() => _service.DeleteIngredientAsync(99));

        _ingredientRepoMock.Verify(r => r.Remove(It.IsAny<Ingredient>()), Times.Never);
        _ingredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task DeleteIngredientAsync_RemovesIngredientAndSaves_WhenFound()
    {
        Ingredient target = new() { Id = 5, Name = "Butter" };
        _ingredientRepoMock
            .Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(target);

        await _service.DeleteIngredientAsync(5);

        _ingredientRepoMock.Verify(r => r.Remove(target), Times.Once);
        _ingredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region EditIngredientAsync

    [Test]
    public void EditIngredientAsync_ThrowsArgumentException_WhenNotFound()
    {
        _ingredientRepoMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Ingredient?)null);

        Assert.ThrowsAsync<ArgumentException>(() =>
            _service.EditIngredientAsync(new IngredientEditModel { Id = 99, Name = "Salt" }));

        _ingredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public void EditIngredientAsync_ThrowsInvalidOperation_WhenAnotherIngredientHasSameName()
    {
        Ingredient existing = new() { Id = 1, Name = "Salt" };
        List<Ingredient> allIngredients = new()
        {
            existing,
            new() { Id = 2, Name = "Pepper" }
        };

        _ingredientRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _ingredientRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(allIngredients.BuildMock());
        _ingredientRepoMock.Setup(r => r.GetAll()).Returns(allIngredients.BuildMock());
        _ingredientRepoMock
            .Setup(r => r.ExistsByNameAsync(It.Is<string>(s => s.Equals("Pepper", StringComparison.OrdinalIgnoreCase))))
            .ReturnsAsync(true);

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.EditIngredientAsync(new IngredientEditModel { Id = 1, Name = "  pepper  " }));

        Assert.That(existing.Name, Is.EqualTo("Salt"));
        _ingredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task EditIngredientAsync_UpdatesAndSaves_WhenRecastingSameIngredientName()
    {
        Ingredient existing = new() { Id = 1, Name = "salt" };
        List<Ingredient> allIngredients = new()
        {
            existing,
            new() { Id = 2, Name = "Pepper" }
        };

        _ingredientRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _ingredientRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(allIngredients.BuildMock());
        _ingredientRepoMock.Setup(r => r.GetAll()).Returns(allIngredients.BuildMock());
        // Truthful to DB: "salt" already exists (on Id = 1 itself)
        _ingredientRepoMock
            .Setup(r => r.ExistsByNameAsync(It.Is<string>(s => s.Equals("Salt", StringComparison.OrdinalIgnoreCase))))
            .ReturnsAsync(true);

        await _service.EditIngredientAsync(new IngredientEditModel { Id = 1, Name = "  Salt  " });

        Assert.That(existing.Name, Is.EqualTo("Salt"));
        _ingredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task EditIngredientAsync_UpdatesTrimmedNameAndSaves_WhenRenamingToUniqueName()
    {
        Ingredient existing = new() { Id = 1, Name = "Salt" };
        List<Ingredient> allIngredients = new()
        {
            existing,
            new() { Id = 2, Name = "Pepper" }
        };

        _ingredientRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _ingredientRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(allIngredients.BuildMock());
        _ingredientRepoMock.Setup(r => r.GetAll()).Returns(allIngredients.BuildMock());
        _ingredientRepoMock.Setup(r => r.ExistsByNameAsync("Sea Salt")).ReturnsAsync(false);

        await _service.EditIngredientAsync(new IngredientEditModel { Id = 1, Name = "  Sea Salt  " });

        Assert.That(existing.Name, Is.EqualTo("Sea Salt"));
        _ingredientRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region Get Methods

    [Test]
    public async Task GetIngredientForCreateAsync_ReturnsEmptyModel()
    {
        IngredientCreateModel result = await _service.GetIngredientForCreateAsync();

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void GetIngredientForDeleteAsync_ThrowsArgumentException_WhenNotFound()
    {
        _ingredientRepoMock
            .Setup(r => r.GetFullIngredientAsync(99))
            .ReturnsAsync((Ingredient?)null);

        Assert.ThrowsAsync<ArgumentException>(() => _service.GetIngredientForDeleteAsync(99));
    }

    [Test]
    public async Task GetIngredientForDeleteAsync_ReturnsMappedModelWithRecipesCount_WhenFound()
    {
        Ingredient ingredient = new()
        {
            Id = 3,
            Name = "Flour",
            RecipesIngredients = new List<RecipeIngredient> { new(), new(), new() }
        };

        _ingredientRepoMock
            .Setup(r => r.GetFullIngredientAsync(3))
            .ReturnsAsync(ingredient);

        IngredientDeleteModel result = await _service.GetIngredientForDeleteAsync(3);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Id, Is.EqualTo(3));
            Assert.That(result.Name, Is.EqualTo("Flour"));
            Assert.That(result.RecipesCount, Is.EqualTo(3));
        }
    }

    [Test]
    public void GetIngredientForEditAsync_ThrowsArgumentException_WhenNotFound()
    {
        _ingredientRepoMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Ingredient?)null);

        Assert.ThrowsAsync<ArgumentException>(() => _service.GetIngredientForEditAsync(99));
    }

    [Test]
    public async Task GetIngredientForEditAsync_ReturnsMappedModel_WhenFound()
    {
        _ingredientRepoMock
            .Setup(r => r.GetByIdAsync(4))
            .ReturnsAsync(new Ingredient { Id = 4, Name = "Garlic" });

        IngredientEditModel result = await _service.GetIngredientForEditAsync(4);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Id, Is.EqualTo(4));
            Assert.That(result.Name, Is.EqualTo("Garlic"));
        }
    }

    [Test]
    public async Task GetIngredientForIndexAsync_OrdersByNamePaginatesAndMapsRecipesCount()
    {
        int totalIngredients = IngredientPageSize + 2;
        List<Ingredient> data = Enumerable.Range(1, totalIngredients)
            .Reverse()
            .Select(i => new Ingredient
            {
                Id = i,
                Name = $"Ingredient-{i:D3}",
                RecipesIngredients = i == 1
                    ? new List<RecipeIngredient> { new(), new() }
                    : new List<RecipeIngredient>()
            })
            .ToList();

        _ingredientRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(data.BuildMock());

        PaginationResult<IngredientIndexModel> page1 = await _service.GetIngredientForIndexAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page1.CurrentPage, Is.EqualTo(1));
            Assert.That(page1.TotalPages, Is.EqualTo(2));
            Assert.That(page1.Values, Has.Length.EqualTo(IngredientPageSize));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page1.Values[0].Id, Is.EqualTo(1));
            Assert.That(page1.Values[0].Name, Is.EqualTo("Ingredient-001"));
            Assert.That(page1.Values[0].RecipesCount, Is.EqualTo(2));
        }
    }

    [Test]
    public async Task GetIngredientForIndexAsync_ReturnsRemainingItemsOnSecondPage()
    {
        int totalIngredients = IngredientPageSize + 2;
        List<Ingredient> data = Enumerable.Range(1, totalIngredients)
            .Select(i => new Ingredient
            {
                Id = i,
                Name = $"Ingredient-{i:D3}",
                RecipesIngredients = new List<RecipeIngredient>()
            })
            .ToList();

        _ingredientRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(data.BuildMock());

        PaginationResult<IngredientIndexModel> page2 = await _service.GetIngredientForIndexAsync(2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page2.CurrentPage, Is.EqualTo(2));
            Assert.That(page2.Values, Has.Length.EqualTo(2));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page2.Values[0].Id, Is.EqualTo(IngredientPageSize + 1));
            Assert.That(page2.Values[1].Id, Is.EqualTo(IngredientPageSize + 2));
        }
    }

    [Test]
    public async Task GetIngredientForIndexAsync_ClampsNonPositivePageNumberToOne()
    {
        List<Ingredient> data = new()
        {
            new() { Id = 1, Name = "Salt", RecipesIngredients = new List<RecipeIngredient>() }
        };

        _ingredientRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(data.BuildMock());

        PaginationResult<IngredientIndexModel> result = await _service.GetIngredientForIndexAsync(-3);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.CurrentPage, Is.EqualTo(1));
            Assert.That(result.Values, Has.Length.EqualTo(1));
        }
    }

    [Test]
    public async Task GetDropDownAsync_ReturnsRepositoryResult()
    {
        IngredientDropDownModel[] expected = [new(), new()];
        _ingredientRepoMock
            .Setup(r => r.GetDropDownAsync())
            .ReturnsAsync(expected);

        IngredientDropDownModel[] result = await _service.GetDropDownAsync();

        Assert.That(result, Is.SameAs(expected));
        _ingredientRepoMock.Verify(r => r.GetDropDownAsync(), Times.Once);
    }

    #endregion
}
