namespace Entity.Entities;

/// <summary>
/// Tarif onay durumu seçenekleri.
/// </summary>
public enum RecipeApprovalStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

/// <summary>
/// Yemek tarifi varlık sınıfı.
/// </summary>
public class Recipe
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public int PrepTimeMinutes { get; set; }
    public int CookTimeMinutes { get; set; }
    public int Servings { get; set; } = 1;
    public int CaloriesPerServing { get; set; }
    public string? ImageUrl { get; set; }
    public int CategoryId { get; set; }
    public string? CreatedByUserId { get; set; }
    public bool IsApproved { get; set; } = true;
    public RecipeApprovalStatus ApprovalStatus { get; set; } = RecipeApprovalStatus.Approved;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewNote { get; set; }

    public Category Category { get; set; } = null!;
    public AppUser? CreatedByUser { get; set; }
    public ICollection<RecipeIngredient> RecipeIngredients { get; set; } = new List<RecipeIngredient>();
    public ICollection<RecipeReview> Reviews { get; set; } = new List<RecipeReview>();
    public ICollection<FavoriteRecipe> Favorites { get; set; } = new List<FavoriteRecipe>();
    public ICollection<CalorieLogEntry> CalorieLogEntries { get; set; } = new List<CalorieLogEntry>();
}
