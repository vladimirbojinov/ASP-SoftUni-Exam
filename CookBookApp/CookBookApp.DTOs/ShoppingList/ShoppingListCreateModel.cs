using CookBookApp.GCommon.Enums;

namespace CookBookApp.DTOs.ShoppingList;

public class ShoppingListCreateModel
{
    public int IngredientId { get; set; }

    public bool IsChecked { get; set; }

    public decimal Quantity { get; set; }

    public MeasurementUnit MeasurementUnit { get; set; }
}
