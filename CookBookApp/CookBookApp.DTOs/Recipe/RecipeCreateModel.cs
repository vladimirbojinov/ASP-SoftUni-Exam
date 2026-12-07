using CookBookApp.DTOs.Category;
using System.ComponentModel.DataAnnotations;
using static CookBookApp.GCommon.Constants.ModelValidationConstants.Recipe;

namespace CookBookApp.DTOs.Recipe;

public class RecipeCreateModel
{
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

    [Required]
    public int CategoryId { get; set; }

    public CategoryDropDownModel[] CategoryDropDown { get; set; } = [];
}
