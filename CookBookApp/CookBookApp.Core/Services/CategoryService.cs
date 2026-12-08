using CookBookApp.Core.Contracts;
using CookBookApp.Data.Repository;
using CookBookApp.Data.Repository.Contracts;
using CookBookApp.DTOs.Category;
using CookBookApp.GCommon.Common;
using CookBookApp.Models;
using Microsoft.EntityFrameworkCore;
using static CookBookApp.GCommon.Constants.ApplicationConstants.PageSize;

namespace CookBookApp.Core.Services;

public class CategoryService(ICategoryRepository categoryRepository) : ICategoryService
{
    public async Task CreateCategoryAsync(CategoryCreateModel model)
    {
        if (await categoryRepository.ExistsByNameAsync(model.Name.Trim()))
            throw new InvalidOperationException("Category already exists!");

        await categoryRepository.AddAsync(new Category()
        {
            Name = model.Name.Trim()
        });

        await categoryRepository.SaveChangesAsync();
    }

    public async Task DeleteCategoryAsync(int id)
    {
        Category category = await categoryRepository.GetByIdAsync(id)
            ?? throw new ArgumentException("Category not found!");

        if (category.Recipes.Count > 0)
            throw new InvalidOperationException("Cannot delete a category that has recipes!");

        categoryRepository.Remove(category);
        await categoryRepository.SaveChangesAsync();
    }

    public async Task EditCategoryAsync(CategoryEditModel model)
    {
        Category category = await categoryRepository.GetByIdAsync(model.Id)
            ?? throw new ArgumentException("Category not found!");

        bool alreadyExists = await categoryRepository
            .GetAllAsNoTracking()
            .AnyAsync(c => c.Id != model.Id && c.Name.ToLower() == model.Name.Trim().ToLower());

        if (alreadyExists)
            throw new InvalidOperationException("Category already exists!");

        category.Name = model.Name.Trim();
        await categoryRepository.SaveChangesAsync();
    }

    public async Task<CategoryCreateModel> GetCategoryForCreateAsync()
    {
        return new();
    }

    public async Task<CategoryDeleteModel> GetCategoryForDeleteAsync(int id)
    {
        Category category = await categoryRepository.GetFullCategoryAsync(id)
            ?? throw new ArgumentException("Category not found!");

        return new CategoryDeleteModel()
        {
            Id = category.Id,
            Name = category.Name,
            RecipesCount = category.Recipes.Count
        };
    }

    public async Task<CategoryEditModel> GetCategoryForEditAsync(int id)
    {
        Category category = await categoryRepository.GetByIdAsync(id)
            ?? throw new ArgumentException("Category not found!");

        return new CategoryEditModel()
        {
            Id = category.Id,
            Name = category.Name
        };
    }

    public async Task<PaginationResult<CategoryIndexModel>> GetCategoryForIndexAsync(int pageNumber)
    {
        pageNumber = Math.Max(pageNumber, 1);

        IQueryable<Category> categories = categoryRepository.GetAllAsNoTracking();

        return new PaginationResult<CategoryIndexModel>(
            await categories
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Select(c => new CategoryIndexModel()
                {
                    Id = c.Id,
                    Name = c.Name,
                    RecipesCount = c.Recipes.Count
                })
                .Skip((pageNumber - 1) * CategoryPageSize)
                .Take(CategoryPageSize)
                .ToArrayAsync(),
            await categories.CountAsync(),
            pageNumber,
            CategoryPageSize
        );
    }

    public async Task<CategoryDropDownModel[]> GetDropDownAsync()
    {
        return await categoryRepository.GetDropDownAsync();
    }
}
