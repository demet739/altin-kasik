using Business.Services;
using DataAccess.Repositories;
using Entity.Entities;

namespace Business.Tests;

public class RecipeModerationServiceTests
{
    [Fact]
    public void Evaluate_ShouldApproveSensibleTurkishRecipe()
    {
        // Arrange
        using var scope = new TestDbScope();
        var service = new RecipeModerationService(new Repository<Recipe>(scope.Context));
        var recipe = new Recipe
        {
            Title = "Kabak Mücveri",
            Description = "Taze kabak, dereotu ve beyaz peynir ile hafif fırın mücveri.",
            Instructions = "1. Kabakları rendeleyip fazla suyunu sıkın.\n2. Yumurta, un, beyaz peynir ve ince kıyılmış dereotunu karıştırın.\n3. Fırın tepsisine kaşıkla paylaştırıp 190 derecede altın rengi olana dek pişirin.",
            PrepTimeMinutes = 15,
            CookTimeMinutes = 25,
            Servings = 4,
            CaloriesPerServing = 215,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = 1, Quantity = 3, Unit = "adet" },
                new() { IngredientId = 2, Quantity = 2, Unit = "adet" }
            }
        };

        // Act
        var result = service.Evaluate(recipe);

        // Assert
        Assert.True(result.IsApproved);
        Assert.Contains("onaylandı", result.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Evaluate_ShouldRejectKeyboardSmashAndGibberishRecipe()
    {
        // Arrange
        using var scope = new TestDbScope();
        var service = new RecipeModerationService(new Repository<Recipe>(scope.Context));
        var recipe = new Recipe
        {
            Title = "asdfghjkl",
            Description = "salla salla bla bla",
            Instructions = "qwer tyui asdf zxcv fghj hjkl qwer zxcv",
            PrepTimeMinutes = 0,
            CookTimeMinutes = 0,
            Servings = 1,
            CaloriesPerServing = 0,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = 1, Quantity = 1, Unit = "adet" }
            }
        };

        // Act
        var result = service.Evaluate(recipe);

        // Assert
        Assert.False(result.IsApproved);
        Assert.Contains("reddedildi", result.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProcessPendingRecipesAsync_ShouldOnlyProcessRecipesOlderThanOneMinute()
    {
        // Arrange
        using var scope = new TestDbScope();
        var category = new Category { Name = "Ana Yemekler", Slug = "ana-yemekler" };
        var ing1 = new Ingredient { Name = "Domates", NormalizedName = "domates", DefaultUnit = "adet" };
        var ing2 = new Ingredient { Name = "Biber", NormalizedName = "biber", DefaultUnit = "adet" };
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.AddRange(ing1, ing2);
        await scope.Context.SaveChangesAsync();

        var freshPending = new Recipe
        {
            Title = "Menemen",
            Slug = "menemen-fresh",
            Description = "Domates ve yeşil biber ile kahvaltılık sıcak menemen.",
            Instructions = "1. Biberleri ince doğrayıp zeytinyağında yumuşatın.\n2. Kabuksuz domatesleri ekleyip suyunu çekene dek pişirin ve yumurta kırın.",
            PrepTimeMinutes = 5,
            CookTimeMinutes = 10,
            Servings = 2,
            CaloriesPerServing = 220,
            CategoryId = category.Id,
            IsApproved = false,
            ApprovalStatus = RecipeApprovalStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow.AddSeconds(-15),
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ing1.Id, Quantity = 3, Unit = "adet" },
                new() { IngredientId = ing2.Id, Quantity = 2, Unit = "adet" }
            }
        };

        var agedGood = new Recipe
        {
            Title = "Fırın Sebze",
            Slug = "firin-sebze-aged",
            Description = "Zeytinyağlı domates ve biber ile sağlıklı fırın yemeği.",
            Instructions = "1. Domates ve biberleri iri doğrayıp fırın kabına yayın.\n2. Zeytinyağı ve tuz gezdirip 200 derece fırında yumuşayana kadar pişirin.",
            PrepTimeMinutes = 10,
            CookTimeMinutes = 25,
            Servings = 4,
            CaloriesPerServing = 160,
            CategoryId = category.Id,
            IsApproved = false,
            ApprovalStatus = RecipeApprovalStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-2),
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ing1.Id, Quantity = 4, Unit = "adet" },
                new() { IngredientId = ing2.Id, Quantity = 3, Unit = "adet" }
            }
        };

        var agedBad = new Recipe
        {
            Title = "deneme asdf",
            Slug = "deneme-asdf",
            Description = "blabla test deneme sallama",
            Instructions = "salla salla salla asdf qwerty zxcv fghj deneme test",
            PrepTimeMinutes = 0,
            CookTimeMinutes = 0,
            Servings = 1,
            CaloriesPerServing = 9999,
            CategoryId = category.Id,
            IsApproved = false,
            ApprovalStatus = RecipeApprovalStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow.AddMinutes(-2),
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ing1.Id, Quantity = 1, Unit = "adet" }
            }
        };

        scope.Context.Recipes.AddRange(freshPending, agedGood, agedBad);
        await scope.Context.SaveChangesAsync();

        var service = new RecipeModerationService(new Repository<Recipe>(scope.Context));

        // Act
        var processed = await service.ProcessPendingRecipesAsync();

        // Assert
        Assert.Equal(2, processed);

        var reloadedFresh = await scope.Context.Recipes.FindAsync(freshPending.Id);
        var reloadedGood = await scope.Context.Recipes.FindAsync(agedGood.Id);
        var reloadedBad = await scope.Context.Recipes.FindAsync(agedBad.Id);

        Assert.Equal(RecipeApprovalStatus.Pending, reloadedFresh!.ApprovalStatus);
        Assert.False(reloadedFresh.IsApproved);

        Assert.Equal(RecipeApprovalStatus.Approved, reloadedGood!.ApprovalStatus);
        Assert.True(reloadedGood.IsApproved);
        Assert.NotNull(reloadedGood.ReviewedAtUtc);
        Assert.Contains("onaylandı", reloadedGood.ReviewNote!, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(RecipeApprovalStatus.Rejected, reloadedBad!.ApprovalStatus);
        Assert.False(reloadedBad.IsApproved);
        Assert.NotNull(reloadedBad.ReviewedAtUtc);
        Assert.Contains("reddedildi", reloadedBad.ReviewNote!, StringComparison.OrdinalIgnoreCase);
    }
}
