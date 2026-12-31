namespace Business.DTOs;

/// <summary>
/// Mutfak ölçü dönüştürücü yanıt DTO'su.
/// </summary>
public class UnitConversionResultDto
{
    public decimal InputValue { get; set; }
    public string FromUnit { get; set; } = string.Empty;
    public string ToUnit { get; set; } = string.Empty;
    public string IngredientType { get; set; } = string.Empty;
    public decimal ResultValue { get; set; }
    public string Description { get; set; } = string.Empty;
}
