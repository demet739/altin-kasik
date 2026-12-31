using Business.Exceptions;
using Business.Services;
using Business.Validators;
using DataAccess.Repositories;
using Entity.Entities;

namespace Business.Tests;

public class CategoryAndIngredientServiceTests
{
    [Fact]
    public async Task CategoryDeleteAsync_ShouldThrowConflictException_WhenCategoryHasRecipes()
    {
        // Arrange
        using var scope = new TestDbScope();
        var category = new Category { Name = "Çorbalar", Slug = "corbalar" };
        scope.Context.Categories.Add(category);
        await scope.Context.SaveChangesAsync();

        scope.Context.Recipes.Add(new Recipe
        {
            Title = "Mercimek Çorbası",
            Slug = "mercimek-corbasi",
            Description = "Sıcak çorba",
            Instructions = "Pişirin.",
            CategoryId = category.Id,
            Servings = 4,
            CaloriesPerServing = 185
        });
        await scope.Context.SaveChangesAsync();

        var service = new CategoryService(
            new Repository<Category>(scope.Context),
            new Repository<Recipe>(scope.Context),
            new CreateOrUpdateCategoryDtoValidator());

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(category.Id));
    }

    [Fact]
    public async Task IngredientDeleteAsync_ShouldThrowConflictException_WhenIngredientIsUsedInRecipe()
    {
        // Arrange
        using var scope = new TestDbScope();
        var category = new Category { Name = "Ana Yemekler", Slug = "ana-yemekler" };
        var ingredient = new Ingredient { Name = "Patlıcan", NormalizedName = "patlıcan", DefaultUnit = "adet" };
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.Add(ingredient);
        await scope.Context.SaveChangesAsync();

        scope.Context.Recipes.Add(new Recipe
        {
            Title = "Karnıyarık",
            Slug = "karniyarik",
            Description = "Klasik yemek",
            Instructions = "Pişirin.",
            CategoryId = category.Id,
            Servings = 4,
            CaloriesPerServing = 360,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ingredient.Id, Quantity = 4, Unit = "adet" }
            }
        });
        await scope.Context.SaveChangesAsync();

        var service = new IngredientService(
            new Repository<Ingredient>(scope.Context),
            new Repository<RecipeIngredient>(scope.Context),
            new CreateOrUpdateIngredientDtoValidator());

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(ingredient.Id));
    }
}
