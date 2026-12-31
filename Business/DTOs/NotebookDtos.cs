namespace Business.DTOs;

/// <summary>
/// Alışveriş not defteri öğesi yanıt DTO'su.
/// </summary>
public class ShoppingNotebookItemDto
{
    public int Id { get; set; }
    public int? IngredientId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public int? RecipeId { get; set; }
    public string? RecipeTitle { get; set; }
    public bool IsPurchased { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>
/// Manuel alışveriş not defteri öğesi ekleme DTO'su.
/// </summary>
public class CreateNotebookItemDto
{
    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1m;
    public string Unit { get; set; } = "adet";
    public int? IngredientId { get; set; }
    public int? RecipeId { get; set; }
}

/// <summary>
/// Tariften eksik malzemeleri not defterine ekleme isteği DTO'su.
/// </summary>
public class AddMissingFromRecipeDto
{
    public int RecipeId { get; set; }
    public List<int>? IngredientIds { get; set; }
}
