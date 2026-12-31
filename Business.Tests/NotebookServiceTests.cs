using Business.DTOs;
using Business.Exceptions;
using Business.Services;
using Business.Validators;
using DataAccess.Repositories;
using Entity.Entities;

namespace Business.Tests;

public class NotebookServiceTests
{
    private static NotebookService CreateService(TestDbScope scope)
    {
        return new NotebookService(
            new Repository<ShoppingNotebookItem>(scope.Context),
            new Repository<Recipe>(scope.Context),
            new Repository<Ingredient>(scope.Context),
            new CreateNotebookItemDtoValidator(),
            new AddMissingFromRecipeDtoValidator());
    }

    [Fact]
    public async Task AddMissingFromRecipeAsync_ShouldAvoidDuplicateUnpurchasedEntries()
    {
        // Arrange
        using var scope = new TestDbScope();
        var user = new AppUser { Id = "user-1", UserName = "u1@test.local", Email = "u1@test.local", FullName = "User 1" };
        var category = new Category { Name = "Zeytinyağlılar", Slug = "zeytinyaglilar" };
        var ing1 = new Ingredient { Name = "Taze Fasulye", NormalizedName = "taze fasulye", DefaultUnit = "gram" };
        var ing2 = new Ingredient { Name = "Zeytinyağı", NormalizedName = "zeytinyağı", DefaultUnit = "yemek kaşığı" };

        scope.Context.Users.Add(user);
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.AddRange(ing1, ing2);
        await scope.Context.SaveChangesAsync();

        var recipe = new Recipe
        {
            Title = "Zeytinyağlı Taze Fasulye",
            Slug = "zeytinyagli-taze-fasulye",
            Description = "Hafif fasulye",
            Instructions = "Pişirin.",
            CategoryId = category.Id,
            Servings = 4,
            CaloriesPerServing = 215,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ing1.Id, Quantity = 500, Unit = "gram" },
                new() { IngredientId = ing2.Id, Quantity = 4, Unit = "yemek kaşığı" }
            }
        };
        scope.Context.Recipes.Add(recipe);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);

        // Act
        var firstAdd = await service.AddMissingFromRecipeAsync(user.Id, new AddMissingFromRecipeDto
        {
            RecipeId = recipe.Id,
            IngredientIds = new List<int> { ing1.Id, ing2.Id }
        });

        var secondAdd = await service.AddMissingFromRecipeAsync(user.Id, new AddMissingFromRecipeDto
        {
            RecipeId = recipe.Id,
            IngredientIds = new List<int> { ing1.Id, ing2.Id }
        });

        var allItems = await service.GetUserItemsAsync(user.Id);

        // Assert
        Assert.Equal(2, firstAdd.Count);
        Assert.Empty(secondAdd);
        Assert.Equal(2, allItems.Count);
    }

    [Fact]
    public async Task TogglePurchasedAsync_ShouldThrowForbiddenExceptionForNonOwner()
    {
        // Arrange
        using var scope = new TestDbScope();
        var owner = new AppUser { Id = "owner-1", UserName = "owner@test.local", Email = "owner@test.local", FullName = "Owner" };
        var intruder = new AppUser { Id = "user-2", UserName = "intruder@test.local", Email = "intruder@test.local", FullName = "Intruder" };
        scope.Context.Users.AddRange(owner, intruder);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);
        var created = await service.AddItemAsync(owner.Id, new CreateNotebookItemDto
        {
            ItemName = "Tereyağı",
            Quantity = 250,
            Unit = "gram"
        });

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.TogglePurchasedAsync(intruder.Id, created.Id));
    }

    [Fact]
    public async Task DeleteItemAsync_ShouldThrowForbiddenExceptionForNonOwner()
    {
        // Arrange
        using var scope = new TestDbScope();
        var owner = new AppUser { Id = "owner-1", UserName = "owner@test.local", Email = "owner@test.local", FullName = "Owner" };
        var intruder = new AppUser { Id = "user-2", UserName = "intruder@test.local", Email = "intruder@test.local", FullName = "Intruder" };
        scope.Context.Users.AddRange(owner, intruder);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);
        var created = await service.AddItemAsync(owner.Id, new CreateNotebookItemDto
        {
            ItemName = "Un",
            Quantity = 1000,
            Unit = "gram"
        });

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.DeleteItemAsync(intruder.Id, created.Id));
    }

    [Fact]
    public async Task AddMissingFromRecipeAsync_ShouldAddAllWhenIngredientIdsNull_AndAllowReAddingPurchasedItem()
    {
        // Arrange
        using var scope = new TestDbScope();
        var user = new AppUser { Id = "user-1", UserName = "u1@test.local", Email = "u1@test.local", FullName = "User 1" };
        var category = new Category { Name = "Çorbalar", Slug = "corbalar" };
        var ing1 = new Ingredient { Name = "Mercimek", NormalizedName = "mercimek", DefaultUnit = "gram" };
        var ing2 = new Ingredient { Name = "Soğan", NormalizedName = "soğan", DefaultUnit = "adet" };

        scope.Context.Users.Add(user);
        scope.Context.Categories.Add(category);
        scope.Context.Ingredients.AddRange(ing1, ing2);
        await scope.Context.SaveChangesAsync();

        var recipe = new Recipe
        {
            Title = "Mercimek Çorbası",
            Slug = "mercimek-corbasi",
            Description = "Klasik",
            Instructions = "Pişirin.",
            CategoryId = category.Id,
            Servings = 4,
            CaloriesPerServing = 185,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new() { IngredientId = ing1.Id, Quantity = 200, Unit = "gram" },
                new() { IngredientId = ing2.Id, Quantity = 1, Unit = "adet" }
            }
        };
        scope.Context.Recipes.Add(recipe);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);

        // Act
        var emptySelection = await service.AddMissingFromRecipeAsync(user.Id, new AddMissingFromRecipeDto
        {
            RecipeId = recipe.Id,
            IngredientIds = new List<int>()
        });
        var allAdded = await service.AddMissingFromRecipeAsync(user.Id, new AddMissingFromRecipeDto
        {
            RecipeId = recipe.Id,
            IngredientIds = null
        });
        await service.TogglePurchasedAsync(user.Id, allAdded[0].Id);
        var reAddedAfterPurchase = await service.AddMissingFromRecipeAsync(user.Id, new AddMissingFromRecipeDto
        {
            RecipeId = recipe.Id,
            IngredientIds = new List<int> { allAdded[0].IngredientId!.Value }
        });

        // Assert
        Assert.Empty(emptySelection);
        Assert.Equal(2, allAdded.Count);
        Assert.Single(reAddedAfterPurchase);
    }

    [Fact]
    public async Task AddItemAsync_ShouldThrowNotFoundException_WhenIngredientIdDoesNotExist()
    {
        // Arrange
        using var scope = new TestDbScope();
        var user = new AppUser { Id = "user-1", UserName = "u1@test.local", Email = "u1@test.local", FullName = "User 1" };
        scope.Context.Users.Add(user);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => service.AddItemAsync(user.Id, new CreateNotebookItemDto
        {
            ItemName = "Olmayan Malzeme",
            Quantity = 1m,
            Unit = "adet",
            IngredientId = 999999
        }));
    }
}
