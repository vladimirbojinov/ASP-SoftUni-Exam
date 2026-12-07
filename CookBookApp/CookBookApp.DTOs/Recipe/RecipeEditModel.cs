using CookBookApp.DTOs.Category;
using CookBookApp.DTOs.Ingredient;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using static CookBookApp.GCommon.Constants.ModelValidationConstants.Recipe;

namespace CookBookApp.DTOs.Recipe;

public class RecipeEditModel
{
    [Required]
    public int Id { get; set; }

    [Required]
    [StringLength(NameMaxLength, MinimumLength = NameMinLength)]
    public string Name { get; set; } = null!;

    [Required]
    [StringLength(InstructionMaxLength, MinimumLength = InstructionMinLength)]
    public string Instructions { get; set; } = null!;

    [Range(PrepTimeMinRange, PrepTimeMaxRange)]
    public int PrepTime { get; set; }

    [Range(CookTimeMinRange, CookTimeMaxRange)]
    public int CookTime { get; set; }

    [Range(ServingsMinRange, ServingsMaxRange)]
    public int Servings { get; set; }

    [Url]
    [StringLength(ImageUrlMaxLength)]
    public string? ImageUrl { get; set; }

    [ValidateNever]
    public IngredientAddRowModel NewIngredient { get; set; }
        = new IngredientAddRowModel();

    public IngredientInputModel[] Ingredients { get; set; } = [];

    public IngredientDropDownModel[] IngredientDropDowns { get; set; } = [];

    [Required]
    public int CategoryId { get; set; }

    public CategoryDropDownModel[] CategoryDropDown { get; set; } = [];
}
