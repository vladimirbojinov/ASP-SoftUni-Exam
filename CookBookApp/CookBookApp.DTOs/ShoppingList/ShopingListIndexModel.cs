using CookBookApp.GCommon.Enums;
using System.ComponentModel.DataAnnotations;

namespace CookBookApp.DTOs.ShoppingList;

public class ShoppingListIndexModel
{
    public int Id { get; set; }

    public int IngredientId { get; set; }

    [Required]
    public string IngredientName { get; set; } = null!;

    public bool IsChecked { get; set; }

    public decimal Quantity { get; set; }

    public MeasurementUnit MeasurementUnit { get; set; }
}
