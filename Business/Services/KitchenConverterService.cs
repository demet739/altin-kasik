using Business.DTOs;
using Business.Exceptions;
using Business.Interfaces;

namespace Business.Services;

/// <summary>
/// Mutfak ölçü birimi ve malzeme yoğunluğu dönüştürücü servisi.
/// </summary>
public class KitchenConverterService : IKitchenConverterService
{
    private static readonly Dictionary<string, decimal> VolumeInMl = new(StringComparer.OrdinalIgnoreCase)
    {
        ["bardak"] = 200m,
        ["yemek_kasigi"] = 15m,
        ["tatli_kasigi"] = 5m,
        ["ml"] = 1m,
        ["litre"] = 1000m
    };

    private static readonly Dictionary<string, decimal> DensityGramsPerMl = new(StringComparer.OrdinalIgnoreCase)
    {
        ["su"] = 1.00m,
        ["sut"] = 1.03m,
        ["yag"] = 0.92m,
        ["un"] = 0.55m,
        ["seker"] = 0.85m
    };

    private static readonly Dictionary<string, string> UnitLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["bardak"] = "su bardağı",
        ["yemek_kasigi"] = "yemek kaşığı",
        ["tatli_kasigi"] = "tatlı kaşığı",
        ["ml"] = "ml",
        ["litre"] = "litre",
        ["gram"] = "gram"
    };

    private static readonly Dictionary<string, string> IngredientLabels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["su"] = "Su",
        ["sut"] = "Süt",
        ["yag"] = "Sıvı Yağ",
        ["un"] = "Un",
        ["seker"] = "Toz Şeker"
    };

    public UnitConversionResultDto Convert(decimal value, string fromUnit, string toUnit, string? ingredientType)
    {
        if (value < 0 || value > 1_000_000m)
        {
            throw new BadRequestException("Miktar 0 ile 1.000.000 arasında olmalıdır.");
        }

        if (string.IsNullOrWhiteSpace(fromUnit) || string.IsNullOrWhiteSpace(toUnit))
        {
            throw new BadRequestException("Kaynak ve hedef ölçü birimleri zorunludur.");
        }

        var normalizedFrom = fromUnit.Trim().ToLowerInvariant();
        var normalizedTo = toUnit.Trim().ToLowerInvariant();
        var normalizedIngredient = string.IsNullOrWhiteSpace(ingredientType)
            ? "su"
            : ingredientType.Trim().ToLowerInvariant();

        var isFromGram = normalizedFrom == "gram";
        var isToGram = normalizedTo == "gram";

        if (!isFromGram && !VolumeInMl.ContainsKey(normalizedFrom))
        {
            throw new BadRequestException($"Desteklenmeyen kaynak ölçü birimi: '{fromUnit}'.");
        }

        if (!isToGram && !VolumeInMl.ContainsKey(normalizedTo))
        {
            throw new BadRequestException($"Desteklenmeyen hedef ölçü birimi: '{toUnit}'.");
        }

        if (!DensityGramsPerMl.TryGetValue(normalizedIngredient, out var density))
        {
            throw new BadRequestException($"Desteklenmeyen malzeme tipi: '{ingredientType}'.");
        }

        decimal rawResult;
        if (isFromGram && isToGram)
        {
            rawResult = value;
        }
        else if (!isFromGram && !isToGram)
        {
            var totalMl = value * VolumeInMl[normalizedFrom];
            rawResult = totalMl / VolumeInMl[normalizedTo];
        }
        else if (!isFromGram && isToGram)
        {
            var totalMl = value * VolumeInMl[normalizedFrom];
            rawResult = totalMl * density;
        }
        else
        {
            var totalMl = value / density;
            rawResult = totalMl / VolumeInMl[normalizedTo];
        }

        var roundedResult = Math.Round(rawResult, 2, MidpointRounding.AwayFromZero);
        var fromLabel = UnitLabels[normalizedFrom];
        var toLabel = UnitLabels[normalizedTo];
        var ingredientLabel = IngredientLabels[normalizedIngredient];

        return new UnitConversionResultDto
        {
            InputValue = value,
            FromUnit = normalizedFrom,
            ToUnit = normalizedTo,
            IngredientType = normalizedIngredient,
            ResultValue = roundedResult,
            Description = $"{value:0.##} {fromLabel} ({ingredientLabel}) = {roundedResult:0.##} {toLabel}"
        };
    }
}
