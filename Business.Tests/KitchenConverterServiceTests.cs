using Business.Exceptions;
using Business.Services;

namespace Business.Tests;

public class KitchenConverterServiceTests
{
    private readonly KitchenConverterService _service = new();

    [Fact]
    public void Convert_ShouldApplyIngredientDensityAccurately()
    {
        // Arrange & Act
        var flourResult = _service.Convert(1m, "bardak", "gram", "un");
        var waterResult = _service.Convert(1m, "bardak", "gram", "su");
        var spoonResult = _service.Convert(1m, "yemek_kasigi", "tatli_kasigi", "su");

        // Assert
        Assert.Equal(110m, flourResult.ResultValue);
        Assert.Equal(200m, waterResult.ResultValue);
        Assert.Equal(3m, spoonResult.ResultValue);
    }

    [Fact]
    public void Convert_ShouldThrowBadRequestForNegativeValueOrUnknownUnit()
    {
        // Arrange, Act & Assert
        Assert.Throws<BadRequestException>(() => _service.Convert(-1m, "bardak", "gram", "un"));
        Assert.Throws<BadRequestException>(() => _service.Convert(1m, "fincan", "gram", "un"));
        Assert.Throws<BadRequestException>(() => _service.Convert(1m, "bardak", "gram", "cikolata"));
    }

    [Fact]
    public void Convert_ShouldReturnZeroForZeroInput_AndConvertGramToVolume()
    {
        // Arrange & Act
        var zeroResult = _service.Convert(0m, "bardak", "gram", "un");
        var reverseFlour = _service.Convert(110m, "gram", "bardak", "un");
        var reverseOil = _service.Convert(184m, "gram", "bardak", "yag");

        // Assert
        Assert.Equal(0m, zeroResult.ResultValue);
        Assert.Equal(1m, reverseFlour.ResultValue);
        Assert.Equal(1m, reverseOil.ResultValue);
    }

    [Fact]
    public void Convert_ShouldThrowBadRequest_WhenValueExceedsUpperBound()
    {
        // Arrange, Act & Assert
        Assert.Throws<BadRequestException>(() => _service.Convert(1_000_000.01m, "litre", "gram", "un"));
        Assert.Throws<BadRequestException>(() => _service.Convert(decimal.MaxValue, "litre", "gram", "un"));
    }
}
