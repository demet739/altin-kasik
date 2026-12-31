using Business.DTOs;
using Business.Validators;

namespace Business.Tests;

public class ValidationTests
{
    [Fact]
    public void CreateReviewValidator_ShouldRejectOutOfRangeRating()
    {
        // Arrange
        var validator = new CreateReviewDtoValidator();
        var invalidDto = new CreateReviewDto { Rating = 6, Comment = "Harika bir tarif!" };

        // Act
        var result = validator.Validate(invalidDto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateReviewDto.Rating));
    }

    [Fact]
    public void CreateCalorieLogValidator_ShouldRejectZeroServingsAndNegativeCalories()
    {
        // Arrange
        var validator = new CreateCalorieLogDtoValidator();
        var invalidDto = new CreateCalorieLogDto
        {
            FoodName = "Test Yemek",
            Servings = 0m,
            CaloriesPerServing = -50
        };

        // Act
        var result = validator.Validate(invalidDto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCalorieLogDto.Servings));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCalorieLogDto.CaloriesPerServing));
    }

    [Fact]
    public void CreateOrUpdateRecipeValidator_ShouldRejectDuplicateIngredientIds()
    {
        // Arrange
        var validator = new CreateOrUpdateRecipeDtoValidator();
        var invalidDto = new CreateOrUpdateRecipeDto
        {
            Title = "Test Tarif",
            Description = "Açıklama",
            Instructions = "Adımlar",
            PrepTimeMinutes = 10,
            CookTimeMinutes = 20,
            Servings = 4,
            CaloriesPerServing = 200,
            CategoryId = 1,
            Ingredients = new List<RecipeIngredientInputDto>
            {
                new() { IngredientId = 5, Quantity = 100, Unit = "gram" },
                new() { IngredientId = 5, Quantity = 50, Unit = "gram" }
            }
        };

        // Act
        var result = validator.Validate(invalidDto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrUpdateRecipeDto.Ingredients));
    }

    [Fact]
    public void RecipeMatchValidator_ShouldRejectEmptyIngredientIds()
    {
        // Arrange
        var validator = new RecipeMatchRequestDtoValidator();
        var invalidDto = new RecipeMatchRequestDto { IngredientIds = new List<int>() };

        // Act
        var result = validator.Validate(invalidDto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RecipeMatchRequestDto.IngredientIds));
    }

    [Fact]
    public void CreateNotebookItemValidator_ShouldRejectNonPositiveQuantity()
    {
        // Arrange
        var validator = new CreateNotebookItemDtoValidator();
        var invalidDto = new CreateNotebookItemDto { ItemName = "Domates", Quantity = 0m, Unit = "adet" };

        // Act
        var result = validator.Validate(invalidDto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateNotebookItemDto.Quantity));
    }

    [Fact]
    public void RegisterValidator_ShouldRejectInvalidEmailAndShortPassword()
    {
        // Arrange
        var validator = new RegisterDtoValidator();
        var invalidDto = new RegisterDto { FullName = "Ali", Email = "not-an-email", Password = "123" };

        // Act
        var result = validator.Validate(invalidDto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterDto.Email));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterDto.Password));
    }

    [Fact]
    public void CreateCalorieLogValidator_ShouldRejectExcessiveServingsAndCaloriesPerServing()
    {
        // Arrange
        var validator = new CreateCalorieLogDtoValidator();
        var invalidDto = new CreateCalorieLogDto
        {
            FoodName = "Dev Porsiyon",
            Servings = 101m,
            CaloriesPerServing = 50_001
        };

        // Act
        var result = validator.Validate(invalidDto);

        // Assert
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCalorieLogDto.Servings));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCalorieLogDto.CaloriesPerServing));
    }
}
