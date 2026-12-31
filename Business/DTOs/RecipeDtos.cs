namespace Business.DTOs;

/// <summary>
/// Tarif özet yanıt DTO'su.
/// </summary>
public class RecipeSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int PrepTimeMinutes { get; set; }
    public int CookTimeMinutes { get; set; }
    public int Servings { get; set; }
    public int CaloriesPerServing { get; set; }
    public string? ImageUrl { get; set; }
    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }
    public bool IsFavorite { get; set; }
    public bool IsApproved { get; set; }
    public string ApprovalStatus { get; set; } = "Approved";
    public string ApprovalStatusLabel { get; set; } = "Onaylandı";
    public string? CreatedByUserId { get; set; }
    public string? CreatedByUserName { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewNote { get; set; }
}

/// <summary>
/// Tarif içindeki malzeme kalemi DTO'su.
/// </summary>
public class RecipeIngredientDto
{
    public int IngredientId { get; set; }
    public string IngredientName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

/// <summary>
/// Tarif detay yanıt DTO'su.
/// </summary>
public class RecipeDetailDto : RecipeSummaryDto
{
    public string Instructions { get; set; } = string.Empty;
    public List<RecipeIngredientDto> Ingredients { get; set; } = new();
    public List<ReviewDto> Reviews { get; set; } = new();
}

/// <summary>
/// Dolabımda Ne Var eşleştirme isteği DTO'su.
/// </summary>
public class RecipeMatchRequestDto
{
    public List<int> IngredientIds { get; set; } = new();
}

/// <summary>
/// Tarif eşleştirme sonucu DTO'su.
/// </summary>
public class RecipeMatchDto
{
    public RecipeSummaryDto Recipe { get; set; } = new();
    public decimal MatchPercentage { get; set; }
    public int MatchedCount { get; set; }
    public int TotalIngredientsCount { get; set; }
    public List<RecipeIngredientDto> MatchedIngredients { get; set; } = new();
    public List<RecipeIngredientDto> MissingIngredients { get; set; } = new();
}

/// <summary>
/// Tarif oluşturma/güncellemede kullanılan malzeme girdi DTO'su.
/// Mevcut malzeme ID'si veya serbest metin olarak yeni malzeme adı kabul eder.
/// </summary>
public class RecipeIngredientInputDto
{
    public int? IngredientId { get; set; }
    public string? IngredientName { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

/// <summary>
/// Tarif oluşturma ve güncelleme isteği DTO'su.
/// </summary>
public class CreateOrUpdateRecipeDto
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public int PrepTimeMinutes { get; set; }
    public int CookTimeMinutes { get; set; }
    public int Servings { get; set; } = 1;
    public int CaloriesPerServing { get; set; }
    public string? ImageUrl { get; set; }
    public int CategoryId { get; set; }
    public List<RecipeIngredientInputDto> Ingredients { get; set; } = new();
}

/// <summary>
/// Favori ekleme yanıt DTO'su.
/// </summary>
public class FavoriteStatusDto
{
    public int RecipeId { get; set; }
    public bool IsFavorite { get; set; }
}
