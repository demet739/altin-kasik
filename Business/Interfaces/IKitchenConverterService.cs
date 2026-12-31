using Business.DTOs;

namespace Business.Interfaces;

/// <summary>
/// Mutfak ölçü birimi dönüştürücü servisi arayüzü.
/// </summary>
public interface IKitchenConverterService
{
    UnitConversionResultDto Convert(decimal value, string fromUnit, string toUnit, string? ingredientType);
}
