using CookBookApp.Core.Services;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Category;
using CookBookApp.GCommon.Common;
using CookBookApp.Models;
using MockQueryable;
using Moq;
using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;

namespace CookBookApp.Tests;

[TestFixture]
public class CategoryServiceTests
{
    private Mock<ICategoryRepository> _categoryRepoMock = null!;
    private CategoryService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _categoryRepoMock = new Mock<ICategoryRepository>();
        _service = new CategoryService(_categoryRepoMock.Object);
    }

    #region CreateCategoryAsync

    [Test]
    public void CreateCategoryAsync_ThrowsInvalidOperation_WhenNameAlreadyExists()
    {
        List<Category> existing = new()
        {
            new() { Id = 1, Name = "Breakfast" }
        };

        _categoryRepoMock
            .Setup(r => r.ExistsByNameAsync("Breakfast"))
            .ReturnsAsync(true);
        _categoryRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(existing.BuildMock());

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.CreateCategoryAsync(new CategoryCreateModel { Name = "  Breakfast  " }));

        _categoryRepoMock.Verify(r => r.AddAsync(It.IsAny<Category>()), Times.Never);
        _categoryRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task CreateCategoryAsync_AddsTrimmedCategoryAndSaves_WhenValid()
    {
        _categoryRepoMock
            .Setup(r => r.ExistsByNameAsync("Soups"))
            .ReturnsAsync(false);
        _categoryRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(new List<Category>().BuildMock());

        await _service.CreateCategoryAsync(new CategoryCreateModel { Name = "  Soups  " });

        _categoryRepoMock.Verify(
            r => r.AddAsync(It.Is<Category>(c => c.Name == "Soups")),
            Times.Once);
        _categoryRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region DeleteCategoryAsync

    [Test]
    public void DeleteCategoryAsync_ThrowsArgumentException_WhenNotFound()
    {
        _categoryRepoMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Category?)null);
        _categoryRepoMock
            .Setup(r => r.GetFullCategoryAsync(99))
            .ReturnsAsync((Category?)null);

        Assert.ThrowsAsync<ArgumentException>(() => _service.DeleteCategoryAsync(99));

        _categoryRepoMock.Verify(r => r.Remove(It.IsAny<Category>()), Times.Never);
        _categoryRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public void DeleteCategoryAsync_ThrowsInvalidOperation_WhenCategoryHasRecipes()
    {
        Category categoryInUse = new()
        {
            Id = 2,
            Name = "Main Course",
            Recipes = new List<Recipe>
            {
                new() { Id = 10, CategoryId = 2, Name = "Pasta" }
            }
        };

        _categoryRepoMock
            .Setup(r => r.GetByIdAsync(2))
            .ReturnsAsync(categoryInUse);
        _categoryRepoMock
            .Setup(r => r.GetFullCategoryAsync(2))
            .ReturnsAsync(categoryInUse);

        Assert.ThrowsAsync<InvalidOperationException>(() => _service.DeleteCategoryAsync(2));

        _categoryRepoMock.Verify(r => r.Remove(It.IsAny<Category>()), Times.Never);
        _categoryRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task DeleteCategoryAsync_RemovesCategoryAndSaves_WhenFoundAndUnused()
    {
        Category target = new()
        {
            Id = 5,
            Name = "Snacks",
            Recipes = new List<Recipe>()
        };

        _categoryRepoMock
            .Setup(r => r.GetByIdAsync(5))
            .ReturnsAsync(target);
        _categoryRepoMock
            .Setup(r => r.GetFullCategoryAsync(5))
            .ReturnsAsync(target);

        await _service.DeleteCategoryAsync(5);

        _categoryRepoMock.Verify(r => r.Remove(target), Times.Once);
        _categoryRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region EditCategoryAsync

    [Test]
    public void EditCategoryAsync_ThrowsArgumentException_WhenNotFound()
    {
        _categoryRepoMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Category?)null);

        Assert.ThrowsAsync<ArgumentException>(() =>
            _service.EditCategoryAsync(new CategoryEditModel { Id = 99, Name = "Breakfast" }));

        _categoryRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public void EditCategoryAsync_ThrowsInvalidOperation_WhenAnotherCategoryHasSameName()
    {
        Category existing = new() { Id = 1, Name = "Breakfast" };
        List<Category> allCategories = new()
        {
            existing,
            new() { Id = 2, Name = "Dessert" }
        };

        _categoryRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _categoryRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(allCategories.BuildMock());
        _categoryRepoMock.Setup(r => r.GetAll()).Returns(allCategories.BuildMock());
        _categoryRepoMock
            .Setup(r => r.ExistsByNameAsync(It.Is<string>(s => s.Equals("Dessert", StringComparison.OrdinalIgnoreCase))))
            .ReturnsAsync(true);

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.EditCategoryAsync(new CategoryEditModel { Id = 1, Name = "  dessert  " }));

        Assert.That(existing.Name, Is.EqualTo("Breakfast"));
        _categoryRepoMock.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Test]
    public async Task EditCategoryAsync_UpdatesAndSaves_WhenRecastingSameCategoryName()
    {
        Category existing = new() { Id = 1, Name = "breakfast" };
        List<Category> allCategories = new()
        {
            existing,
            new() { Id = 2, Name = "Dessert" }
        };

        _categoryRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _categoryRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(allCategories.BuildMock());
        _categoryRepoMock.Setup(r => r.GetAll()).Returns(allCategories.BuildMock());
        _categoryRepoMock
            .Setup(r => r.ExistsByNameAsync(It.Is<string>(s => s.Equals("Breakfast", StringComparison.OrdinalIgnoreCase))))
            .ReturnsAsync(true);

        await _service.EditCategoryAsync(new CategoryEditModel { Id = 1, Name = "  Breakfast  " });

        Assert.That(existing.Name, Is.EqualTo("Breakfast"));
        _categoryRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Test]
    public async Task EditCategoryAsync_UpdatesTrimmedNameAndSaves_WhenRenamingToUniqueName()
    {
        Category existing = new() { Id = 1, Name = "Breakfast" };
        List<Category> allCategories = new()
        {
            existing,
            new() { Id = 2, Name = "Dessert" }
        };

        _categoryRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);
        _categoryRepoMock.Setup(r => r.GetAllAsNoTracking()).Returns(allCategories.BuildMock());
        _categoryRepoMock.Setup(r => r.GetAll()).Returns(allCategories.BuildMock());
        _categoryRepoMock.Setup(r => r.ExistsByNameAsync("Brunch")).ReturnsAsync(false);

        await _service.EditCategoryAsync(new CategoryEditModel { Id = 1, Name = "  Brunch  " });

        Assert.That(existing.Name, Is.EqualTo("Brunch"));
        _categoryRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    #endregion

    #region Get Methods

    [Test]
    public async Task GetCategoryForCreateAsync_ReturnsEmptyModel()
    {
        CategoryCreateModel result = await _service.GetCategoryForCreateAsync();

        Assert.That(result, Is.Not.Null);
    }

    [Test]
    public void GetCategoryForDeleteAsync_ThrowsArgumentException_WhenNotFound()
    {
        _categoryRepoMock
            .Setup(r => r.GetFullCategoryAsync(99))
            .ReturnsAsync((Category?)null);

        Assert.ThrowsAsync<ArgumentException>(() => _service.GetCategoryForDeleteAsync(99));
    }

    [Test]
    public async Task GetCategoryForDeleteAsync_ReturnsMappedModelWithRecipesCount_WhenFound()
    {
        Category category = new()
        {
            Id = 3,
            Name = "Salads",
            Recipes = new List<Recipe> { new(), new(), new() }
        };

        _categoryRepoMock
            .Setup(r => r.GetFullCategoryAsync(3))
            .ReturnsAsync(category);

        CategoryDeleteModel result = await _service.GetCategoryForDeleteAsync(3);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Id, Is.EqualTo(3));
            Assert.That(result.Name, Is.EqualTo("Salads"));
            Assert.That(result.RecipesCount, Is.EqualTo(3));
        }
    }

    [Test]
    public void GetCategoryForEditAsync_ThrowsArgumentException_WhenNotFound()
    {
        _categoryRepoMock
            .Setup(r => r.GetByIdAsync(99))
            .ReturnsAsync((Category?)null);

        Assert.ThrowsAsync<ArgumentException>(() => _service.GetCategoryForEditAsync(99));
    }

    [Test]
    public async Task GetCategoryForEditAsync_ReturnsMappedModel_WhenFound()
    {
        _categoryRepoMock
            .Setup(r => r.GetByIdAsync(4))
            .ReturnsAsync(new Category { Id = 4, Name = "Appetizers" });

        CategoryEditModel result = await _service.GetCategoryForEditAsync(4);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Id, Is.EqualTo(4));
            Assert.That(result.Name, Is.EqualTo("Appetizers"));
        }
    }

    [Test]
    public async Task GetCategoryForIndexAsync_OrdersByNamePaginatesAndMapsRecipesCount()
    {
        int totalCategories = CategoryPageSize + 2;
        List<Category> data = Enumerable.Range(1, totalCategories)
            .Reverse()
            .Select(i => new Category
            {
                Id = i,
                Name = $"Category-{i:D3}",
                Recipes = i == 1
                    ? new List<Recipe> { new(), new() }
                    : new List<Recipe>()
            })
            .ToList();

        _categoryRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(data.BuildMock());

        PaginationResult<CategoryIndexModel> page1 = await _service.GetCategoryForIndexAsync(1);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page1.CurrentPage, Is.EqualTo(1));
            Assert.That(page1.TotalPages, Is.EqualTo(2));
            Assert.That(page1.Values, Has.Length.EqualTo(CategoryPageSize));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page1.Values[0].Id, Is.EqualTo(1));
            Assert.That(page1.Values[0].Name, Is.EqualTo("Category-001"));
            Assert.That(page1.Values[0].RecipesCount, Is.EqualTo(2));
        }
    }

    [Test]
    public async Task GetCategoryForIndexAsync_ReturnsRemainingItemsOnSecondPage()
    {
        int totalCategories = CategoryPageSize + 2;
        List<Category> data = Enumerable.Range(1, totalCategories)
            .Select(i => new Category
            {
                Id = i,
                Name = $"Category-{i:D3}",
                Recipes = new List<Recipe>()
            })
            .ToList();

        _categoryRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(data.BuildMock());

        PaginationResult<CategoryIndexModel> page2 = await _service.GetCategoryForIndexAsync(2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page2.CurrentPage, Is.EqualTo(2));
            Assert.That(page2.Values, Has.Length.EqualTo(2));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page2.Values[0].Id, Is.EqualTo(CategoryPageSize + 1));
            Assert.That(page2.Values[1].Id, Is.EqualTo(CategoryPageSize + 2));
        }
    }

    [Test]
    public async Task GetCategoryForIndexAsync_ClampsNonPositivePageNumberToOne()
    {
        List<Category> data = new()
        {
            new() { Id = 1, Name = "Breakfast", Recipes = new List<Recipe>() }
        };

        _categoryRepoMock
            .Setup(r => r.GetAllAsNoTracking())
            .Returns(data.BuildMock());

        PaginationResult<CategoryIndexModel> result = await _service.GetCategoryForIndexAsync(-2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.CurrentPage, Is.EqualTo(1));
            Assert.That(result.Values, Has.Length.EqualTo(1));
        }
    }

    [Test]
    public async Task GetDropDownAsync_ReturnsRepositoryResult()
    {
        CategoryDropDownModel[] expected = [new(), new()];
        _categoryRepoMock
            .Setup(r => r.GetDropDownAsync())
            .ReturnsAsync(expected);

        CategoryDropDownModel[] result = await _service.GetDropDownAsync();

        Assert.That(result, Is.SameAs(expected));
        _categoryRepoMock.Verify(r => r.GetDropDownAsync(), Times.Once);
    }

    #endregion
}
