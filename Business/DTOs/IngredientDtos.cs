namespace Business.DTOs;

/// <summary>
/// Malzeme yanıt DTO'su.
/// </summary>
public class IngredientDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DefaultUnit { get; set; } = string.Empty;
    public decimal CaloriesPer100g { get; set; }
}

/// <summary>
/// Malzeme oluşturma ve güncelleme isteği DTO'su.
/// </summary>
public class CreateOrUpdateIngredientDto
{
    public string Name { get; set; } = string.Empty;
    public string DefaultUnit { get; set; } = "gram";
    public decimal CaloriesPer100g { get; set; }
}
