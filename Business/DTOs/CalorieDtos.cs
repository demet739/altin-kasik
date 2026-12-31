namespace Business.DTOs;

/// <summary>
/// Kalori günlüğü kaydı DTO'su.
/// </summary>
public class CalorieLogEntryDto
{
    public int Id { get; set; }
    public int? RecipeId { get; set; }
    public string FoodName { get; set; } = string.Empty;
    public decimal Servings { get; set; }
    public int CaloriesPerServing { get; set; }
    public int TotalCalories { get; set; }
    public DateOnly LoggedDate { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>
/// Günlük toplam kalori özeti DTO'su.
/// </summary>
public class DailyCalorieSummaryDto
{
    public DateOnly Date { get; set; }
    public int TotalCalories { get; set; }
    public List<CalorieLogEntryDto> Entries { get; set; } = new();
}

/// <summary>
/// Kalori kaydı ekleme isteği DTO'su.
/// </summary>
public class CreateCalorieLogDto
{
    public int? RecipeId { get; set; }
    public string? FoodName { get; set; }
    public decimal Servings { get; set; } = 1m;
    public int? CaloriesPerServing { get; set; }
    public DateOnly? LoggedDate { get; set; }
}
