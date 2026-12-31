using Business.DTOs;
using Business.Services;
using Business.Validators;
using DataAccess.Repositories;
using Entity.Entities;

namespace Business.Tests;

public class RecipeServiceTests
{
    private static RecipeService CreateService(TestDbScope scope)
    {
        return new RecipeService(
            new Repository<Recipe>(scope.Context),
            new Repository<Category>(scope.Context),
            new Repository<Ingredient>(scope.Context),
            new Repository<RecipeIngredient>(scope.Context),
            new Repository<FavoriteRecipe>(scope.Context),
            new CreateOrUpdateRecipeDtoValidator(),
            new RecipeMatchRequestDtoValidator());
    }

    [Fact]
    public async Task MatchRecipesAsync_ShouldCalculateExactMatchPercentageAndSortDescending()
    {
        // Arrange
        using var scope = new TestDbScope();
        var category = new Category { Name = "Çorbalar", Slug = "corbalar" };
        var ing1 = new Ingredient { Name = "Kırmızı Mercimek", NormalizedName = "kırmızı mercimek", DefaultUnit = "gram" };
        var ing2 = new Ingredient { Name = "Soğan", NormalizedName = "soğan", DefaultUnit = "adet" };
        var ing3 = new Ingredient { Name = "Havuç", NormalizedName = "havuç", DefaultUnit = "adet" };
        var ing4 = new Ingredient { Name = "Pirinç", NormalizedName = "pirinç", DefaultUnit = "gram" };

        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.AddRange(ing1, ing2, ing3, ing4);
        await scope.Context.SaveChangesAsync();

        var recipeA = new Recipe
        {
            Title = "Mercimek Çorbası",
            Slug = "mercimek-corbasi",
            Description = "Klasik mercimek",
            Instructions = "Pişirin.",
            CategoryId = category.Id,
            Servings = 4,
            CaloriesPerServing = 185,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ing1.Id, Quantity = 200, Unit = "gram" },
                new() { IngredientId = ing2.Id, Quantity = 1, Unit = "adet" },
                new() { IngredientId = ing3.Id, Quantity = 1, Unit = "adet" }
            }
        };

        var recipeB = new Recipe
        {
            Title = "Pirinç Çorbası",
            Slug = "pirinc-corbasi",
            Description = "Hafif pirinç çorbası",
            Instructions = "Haşlayın.",
            CategoryId = category.Id,
            Servings = 4,
            CaloriesPerServing = 160,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ing2.Id, Quantity = 1, Unit = "adet" },
                new() { IngredientId = ing4.Id, Quantity = 100, Unit = "gram" }
            }
        };

        scope.Context.Recipes.AddRange(recipeA, recipeB);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);
        var request = new RecipeMatchRequestDto { IngredientIds = new List<int> { ing1.Id, ing2.Id } };

        // Act
        var matches = await service.MatchRecipesAsync(request, null);

        // Assert
        Assert.Equal(2, matches.Count);
        Assert.Equal("Mercimek Çorbası", matches[0].Recipe.Title);
        Assert.Equal(66.7m, matches[0].MatchPercentage);
        Assert.Equal(2, matches[0].MatchedCount);
        Assert.Single(matches[0].MissingIngredients);
        Assert.Equal("Havuç", matches[0].MissingIngredients[0].IngredientName);

        Assert.Equal("Pirinç Çorbası", matches[1].Recipe.Title);
        Assert.Equal(50.0m, matches[1].MatchPercentage);
        Assert.Single(matches[1].MatchedIngredients);
        Assert.Single(matches[1].MissingIngredients);
    }

    [Fact]
    public async Task UpdateAsync_ShouldReplaceIngredientsCleanlyWithoutUniqueIndexConflict()
    {
        // Arrange
        using var scope = new TestDbScope();
        var category = new Category { Name = "Tatlılar", Slug = "tatlilar" };
        var ing1 = new Ingredient { Name = "Süt", NormalizedName = "süt", DefaultUnit = "ml" };
        var ing2 = new Ingredient { Name = "Toz Şeker", NormalizedName = "toz şeker", DefaultUnit = "gram" };
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.AddRange(ing1, ing2);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);
        var created = await service.CreateAsync(new CreateOrUpdateRecipeDto
        {
            Title = "Sütlü Tatlı",
            Description = "Hafif tatlı",
            Instructions = "Karıştırıp pişirin.",
            PrepTimeMinutes = 10,
            CookTimeMinutes = 20,
            Servings = 4,
            CaloriesPerServing = 220,
            CategoryId = category.Id,
            Ingredients = new List<RecipeIngredientInputDto>
            {
                new() { IngredientId = ing1.Id, Quantity = 500, Unit = "ml" },
                new() { IngredientId = ing2.Id, Quantity = 100, Unit = "gram" }
            }
        });

        // Act
        var updated = await service.UpdateAsync(created.Id, new CreateOrUpdateRecipeDto
        {
            Title = "Sütlü Tatlı (Güncel)",
            Description = "Güncel hafif tatlı",
            Instructions = "Kısık ateşte pişirin.",
            PrepTimeMinutes = 12,
            CookTimeMinutes = 25,
            Servings = 6,
            CaloriesPerServing = 240,
            CategoryId = category.Id,
            Ingredients = new List<RecipeIngredientInputDto>
            {
                new() { IngredientId = ing1.Id, Quantity = 750, Unit = "ml" },
                new() { IngredientId = ing2.Id, Quantity = 150, Unit = "gram" }
            }
        });

        // Assert
        Assert.Equal("Sütlü Tatlı (Güncel)", updated.Title);
        Assert.Equal(2, updated.Ingredients.Count);
        Assert.Equal(750, updated.Ingredients.First(i => i.IngredientId == ing1.Id).Quantity);
        Assert.Equal(150, updated.Ingredients.First(i => i.IngredientId == ing2.Id).Quantity);
    }

    [Fact]
    public async Task MatchRecipesAsync_ShouldReturnEmptyList_WhenNoIngredientsMatch()
    {
        // Arrange
        using var scope = new TestDbScope();
        var category = new Category { Name = "Çorbalar", Slug = "corbalar" };
        var ing1 = new Ingredient { Name = "Mercimek", NormalizedName = "mercimek", DefaultUnit = "gram" };
        var ing2 = new Ingredient { Name = "Havuç", NormalizedName = "havuç", DefaultUnit = "adet" };
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.AddRange(ing1, ing2);
        await scope.Context.SaveChangesAsync();

        scope.Context.Recipes.Add(new Recipe
        {
            Title = "Mercimek Çorbası",
            Slug = "mercimek-corbasi",
            Description = "Sıcak çorba",
            Instructions = "Pişirin.",
            CategoryId = category.Id,
            Servings = 4,
            CaloriesPerServing = 180,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ing1.Id, Quantity = 200, Unit = "gram" }
            }
        });
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);

        // Act
        var matches = await service.MatchRecipesAsync(new RecipeMatchRequestDto
        {
            IngredientIds = new List<int> { ing2.Id }
        }, null);

        // Assert
        Assert.Empty(matches);
    }

    [Fact]
    public async Task GetPagedAsync_ShouldMatchTurkishCaseInsensitiveSearchByTitleAndIngredient()
    {
        // Arrange
        using var scope = new TestDbScope();
        var category = new Category { Name = "Tatlılar", Slug = "tatlilar" };
        var ing = new Ingredient { Name = "İrmik", NormalizedName = "irmik", DefaultUnit = "gram" };
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.Add(ing);
        await scope.Context.SaveChangesAsync();

        scope.Context.Recipes.Add(new Recipe
        {
            Title = "İrmik Helvası",
            Slug = "irmik-helvasi",
            Description = "Tereyağlı tatlı",
            Instructions = "Kavurun.",
            CategoryId = category.Id,
            Servings = 6,
            CaloriesPerServing = 320,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ing.Id, Quantity = 250, Unit = "gram" }
            }
        });
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);

        // Act
        var upperResult = await service.GetPagedAsync(null, "İRMİK", 1, 12, null);
        var lowerResult = await service.GetPagedAsync(null, "irmik", 1, 12, null);

        // Assert
        Assert.Single(upperResult.Items);
        Assert.Single(lowerResult.Items);
        Assert.Equal("İrmik Helvası", upperResult.Items[0].Title);
    }

    [Fact]
    public async Task SubmitByUserAsync_ShouldSaveAsPendingAndHideFromPublicCatalogUntilApproved()
    {
        // Arrange
        using var scope = new TestDbScope();
        var user = new AppUser { Id = "user-1", UserName = "user1@example.com", Email = "user1@example.com", FullName = "Ayşe Şef" };
        var category = new Category { Name = "Ana Yemekler", Slug = "ana-yemekler" };
        var ing = new Ingredient { Name = "Kabak", NormalizedName = "kabak", DefaultUnit = "adet" };
        scope.Context.Users.Add(user);
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.Add(ing);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);

        // Act - Kullanıcı tarif önerir
        var submitted = await service.SubmitByUserAsync(user.Id, new CreateOrUpdateRecipeDto
        {
            Title = "Anne Mücveri",
            Description = "Hafif kabak mücveri",
            Instructions = "1. Kabakları rendeleyin.\n2. Karıştırıp pişirin.",
            PrepTimeMinutes = 15,
            CookTimeMinutes = 20,
            Servings = 4,
            CaloriesPerServing = 210,
            CategoryId = category.Id,
            Ingredients = new List<RecipeIngredientInputDto>
            {
                new() { IngredientId = ing.Id, Quantity = 3, Unit = "adet" }
            }
        });

        // Assert - Beklemede ve genel katalogda/eşleştirmede gizli
        Assert.False(submitted.IsApproved);
        Assert.Equal("Pending", submitted.ApprovalStatus);
        Assert.Equal("Beklemede", submitted.ApprovalStatusLabel);
        Assert.Equal(user.Id, submitted.CreatedByUserId);

        var publicCatalogBefore = await service.GetPagedAsync(null, null, 1, 12, null);
        Assert.Empty(publicCatalogBefore.Items);

        var matchBefore = await service.MatchRecipesAsync(new RecipeMatchRequestDto { IngredientIds = new List<int> { ing.Id } }, null);
        Assert.Empty(matchBefore);

        // Sahibi ve Admin görebilir, yabancı göremez
        var ownerView = await service.GetByIdAsync(submitted.Id, user.Id, isAdmin: false);
        Assert.Equal("Anne Mücveri", ownerView.Title);
        var adminView = await service.GetByIdAsync(submitted.Id, "admin-1", isAdmin: true);
        Assert.Equal("Anne Mücveri", adminView.Title);
        await Assert.ThrowsAsync<Business.Exceptions.NotFoundException>(() =>
            service.GetByIdAsync(submitted.Id, "other-user", isAdmin: false));

        // Admin onay bekleyenler listesinde görür, onaylayınca genel katalogda görünür
        var pendingList = await service.GetPendingRecipesAsync();
        Assert.Single(pendingList);
        Assert.Equal(submitted.Id, pendingList[0].Id);

        var approved = await service.ApproveAsync(submitted.Id);
        Assert.True(approved.IsApproved);
        Assert.Equal("Approved", approved.ApprovalStatus);
        Assert.Equal("Onaylandı", approved.ApprovalStatusLabel);
        Assert.NotNull(approved.ReviewedAtUtc);

        var publicCatalogAfter = await service.GetPagedAsync(null, null, 1, 12, null);
        Assert.Single(publicCatalogAfter.Items);
        Assert.Equal("Anne Mücveri", publicCatalogAfter.Items[0].Title);
    }

    [Fact]
    public async Task RejectAsync_ShouldKeepRecipeHiddenAndVisibleInMyRecipesAsRejected()
    {
        // Arrange
        using var scope = new TestDbScope();
        var user = new AppUser { Id = "user-2", UserName = "user2@example.com", Email = "user2@example.com", FullName = "Mehmet Şef" };
        var category = new Category { Name = "Tatlılar", Slug = "tatlilar" };
        var ing = new Ingredient { Name = "Elma", NormalizedName = "elma", DefaultUnit = "adet" };
        scope.Context.Users.Add(user);
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.Add(ing);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);
        var submitted = await service.SubmitByUserAsync(user.Id, new CreateOrUpdateRecipeDto
        {
            Title = "Elmalı Deneme",
            Description = "Deneme tarifi",
            Instructions = "1. Pişirin.",
            PrepTimeMinutes = 10,
            CookTimeMinutes = 15,
            Servings = 2,
            CaloriesPerServing = 150,
            CategoryId = category.Id,
            Ingredients = new List<RecipeIngredientInputDto>
            {
                new() { IngredientId = ing.Id, Quantity = 2, Unit = "adet" }
            }
        });

        // Act
        var rejected = await service.RejectAsync(submitted.Id);
        var myRecipes = await service.GetMyRecipesAsync(user.Id);
        var pendingList = await service.GetPendingRecipesAsync();
        var publicCatalog = await service.GetPagedAsync(null, null, 1, 12, null);

        // Assert
        Assert.False(rejected.IsApproved);
        Assert.Equal("Rejected", rejected.ApprovalStatus);
        Assert.Equal("Reddedildi", rejected.ApprovalStatusLabel);
        Assert.Empty(pendingList);
        Assert.Empty(publicCatalog.Items);
        Assert.Single(myRecipes);
        Assert.Equal("Rejected", myRecipes[0].ApprovalStatus);
    }

    [Fact]
    public async Task ReviewService_AddReviewAsync_ShouldRejectPendingRecipe()
    {
        // Arrange
        using var scope = new TestDbScope();
        var user = new AppUser { Id = "user-3", UserName = "user3@example.com", Email = "user3@example.com", FullName = "Zeynep" };
        var category = new Category { Name = "Çorbalar", Slug = "corbalar" };
        var ing = new Ingredient { Name = "Su", NormalizedName = "su", DefaultUnit = "ml" };
        scope.Context.Users.Add(user);
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.Add(ing);
        await scope.Context.SaveChangesAsync();

        var recipeService = CreateService(scope);
        var reviewService = new ReviewService(
            new Repository<RecipeReview>(scope.Context),
            new Repository<Recipe>(scope.Context),
            new CreateReviewDtoValidator());

        var pending = await recipeService.SubmitByUserAsync(user.Id, new CreateOrUpdateRecipeDto
        {
            Title = "Onaysız Çorba",
            Description = "Bekleyen tarif",
            Instructions = "1. Kaynatın.",
            PrepTimeMinutes = 5,
            CookTimeMinutes = 10,
            Servings = 2,
            CaloriesPerServing = 50,
            CategoryId = category.Id,
            Ingredients = new List<RecipeIngredientInputDto>
            {
                new() { IngredientId = ing.Id, Quantity = 500, Unit = "ml" }
            }
        });

        // Act & Assert
        await Assert.ThrowsAsync<Business.Exceptions.NotFoundException>(() =>
            reviewService.AddReviewAsync(pending.Id, user.Id, new CreateReviewDto
            {
                Rating = 5,
                Comment = "Çok güzel"
            }));
    }

    [Fact]
    public async Task SubmitAndUpdateByUserAsync_ShouldAutoCreateCustomIngredientsAndResetToPending()
    {
        // Arrange
        using var scope = new TestDbScope();
        var owner = new AppUser { Id = "owner-1", UserName = "owner@example.com", Email = "owner@example.com", FullName = "Elif" };
        var stranger = new AppUser { Id = "stranger-1", UserName = "stranger@example.com", Email = "stranger@example.com", FullName = "Veli" };
        var category = new Category { Name = "Salatalar", Slug = "salatalar" };
        scope.Context.Users.AddRange(owner, stranger);
        scope.Context.Categories.Add(category);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);

        // Act 1: Listede olmayan serbest metin malzemelerle tarif ekle
        var submitted = await service.SubmitByUserAsync(owner.Id, new CreateOrUpdateRecipeDto
        {
            Title = "Avokado Salatası",
            Description = "Taze avokado ve kuşkonmazlı hafif salata.",
            Instructions = "1. Avokadoyu dilimleyin.\n2. Kuşkonmazları soteleyip üzerine ekleyin.",
            PrepTimeMinutes = 10,
            CookTimeMinutes = 5,
            Servings = 2,
            CaloriesPerServing = 240,
            CategoryId = category.Id,
            Ingredients = new List<RecipeIngredientInputDto>
            {
                new() { IngredientName = "avokado", Quantity = 1, Unit = "adet" },
                new() { IngredientName = "Kuşkonmaz", Quantity = 150, Unit = "gram" }
            }
        });

        Assert.Equal(2, submitted.Ingredients.Count);
        Assert.Contains(submitted.Ingredients, i => i.IngredientName == "Avokado");
        Assert.Contains(submitted.Ingredients, i => i.IngredientName == "Kuşkonmaz");

        // Önce reddet, sonra sahibi düzenleyip yeniden incelemeye göndersin
        var rejected = await service.RejectAsync(submitted.Id);
        Assert.Equal("Rejected", rejected.ApprovalStatus);

        // Başka kullanıcı düzenleyemez (403 ForbiddenException)
        await Assert.ThrowsAsync<Business.Exceptions.ForbiddenException>(() =>
            service.UpdateByUserAsync(submitted.Id, stranger.Id, new CreateOrUpdateRecipeDto
            {
                Title = "Yetkisiz",
                Description = "Yetkisiz düzenleme denemesi",
                Instructions = "1. Deneme.",
                PrepTimeMinutes = 5,
                CookTimeMinutes = 5,
                Servings = 2,
                CaloriesPerServing = 100,
                CategoryId = category.Id,
                Ingredients = new List<RecipeIngredientInputDto>
                {
                    new() { IngredientName = "Avokado", Quantity = 1, Unit = "adet" }
                }
            }));

        // Act 2: Sahibi düzenler -> Pending'e döner ve aynı özel malzeme tekrar eklenmez (reuse!)
        var ingredientCountBefore = scope.Context.Ingredients.Count();
        var updated = await service.UpdateByUserAsync(submitted.Id, owner.Id, new CreateOrUpdateRecipeDto
        {
            Title = "Avokado ve Narlı Salata",
            Description = "Avokado, kuşkonmaz ve nar taneleriyle taze salata.",
            Instructions = "1. Avokadoyu küp doğrayın.\n2. Haşlanmış kuşkonmaz ve nar taneleriyle harmanlayın.",
            PrepTimeMinutes = 10,
            CookTimeMinutes = 8,
            Servings = 2,
            CaloriesPerServing = 250,
            CategoryId = category.Id,
            Ingredients = new List<RecipeIngredientInputDto>
            {
                new() { IngredientName = "AVOKADO", Quantity = 2, Unit = "adet" },
                new() { IngredientName = "Nar Tanesi", Quantity = 50, Unit = "gram" }
            }
        });

        // Assert
        Assert.Equal("Avokado ve Narlı Salata", updated.Title);
        Assert.False(updated.IsApproved);
        Assert.Equal("Pending", updated.ApprovalStatus);
        Assert.Equal("Beklemede", updated.ApprovalStatusLabel);
        Assert.Contains("yeniden", updated.ReviewNote!, StringComparison.OrdinalIgnoreCase);
        // Sadece "Nar Tanesi" yeni eklendi; "Avokado" mevcut kaydı yeniden kullandı
        Assert.Equal(ingredientCountBefore + 1, scope.Context.Ingredients.Count());
    }
}
