using CookBookApp.GCommon.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static CookBookApp.GCommon.Constants.ModelValidationConstants.ShoppingList;

namespace CookBookApp.Models;

public class ShoppingList
{
    [Key]
    public int Id { get; set; }

    [Required]
    [ForeignKey(nameof(User))]
    public string UserId { get; set; } = null!;

    [ForeignKey(nameof(Ingredient))]
    public int IngredientId { get; set; }

    [Column(TypeName = QuantityType)]
    public decimal Quantity { get; set; }

    public MeasurementUnit MeasurementUnit { get; set; }

    public bool IsChecked { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public Ingredient Ingredient { get; set; } = null!;
}
