namespace Entity.Entities;

/// <summary>
/// Günlük kalori takip kaydı varlık sınıfı.
/// </summary>
public class CalorieLogEntry
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int? RecipeId { get; set; }
    public string FoodName { get; set; } = string.Empty;
    public decimal Servings { get; set; } = 1m;
    public int CaloriesPerServing { get; set; }
    public int TotalCalories { get; set; }
    public DateOnly LoggedDate { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public AppUser User { get; set; } = null!;
    public Recipe? Recipe { get; set; }
}
