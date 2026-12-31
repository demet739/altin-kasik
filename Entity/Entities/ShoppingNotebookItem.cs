namespace Entity.Entities;

/// <summary>
/// Kullanıcının alışveriş ve eksik malzeme not defteri öğesi.
/// </summary>
public class ShoppingNotebookItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int? IngredientId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int? RecipeId { get; set; }
    public string? RecipeTitle { get; set; }
    public bool IsPurchased { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public AppUser User { get; set; } = null!;
    public Ingredient? Ingredient { get; set; }
}
