using Business.DTOs;
using Business.Exceptions;
using Business.Services;
using Business.Validators;
using DataAccess.Repositories;
using Entity.Entities;

namespace Business.Tests;

public class CalorieServiceTests
{
    private static CalorieService CreateService(TestDbScope scope)
    {
        return new CalorieService(
            new Repository<CalorieLogEntry>(scope.Context),
            new Repository<Recipe>(scope.Context),
            new CreateCalorieLogDtoValidator());
    }

    [Fact]
    public async Task AddEntryAndGetDailySummaryAsync_ShouldComputeProportionalCaloriesAndAggregateByDate()
    {
        // Arrange
        using var scope = new TestDbScope();
        var user = new AppUser { Id = "user-1", UserName = "user1@test.local", Email = "user1@test.local", FullName = "Test User" };
        var category = new Category { Name = "Ana Yemekler", Slug = "ana-yemekler" };
        scope.Context.Users.Add(user);
        scope.Context.Categories.Add(category);
        await scope.Context.SaveChangesAsync();

        var recipe = new Recipe
        {
            Title = "Karnıyarık",
            Slug = "karniyarik",
            Description = "Klasik karnıyarık",
            Instructions = "Fırınlayın.",
            CategoryId = category.Id,
            Servings = 4,
            CaloriesPerServing = 360
        };
        scope.Context.Recipes.Add(recipe);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);
        var targetDate = new DateOnly(2026, 12, 24);

        // Act
        var recipeEntry = await service.AddEntryAsync(user.Id, new CreateCalorieLogDto
        {
            RecipeId = recipe.Id,
            Servings = 1.5m,
            LoggedDate = targetDate
        });

        var customEntry = await service.AddEntryAsync(user.Id, new CreateCalorieLogDto
        {
            FoodName = "Ayran",
            Servings = 1m,
            CaloriesPerServing = 75,
            LoggedDate = targetDate
        });

        var summary = await service.GetDailySummaryAsync(user.Id, targetDate);

        // Assert
        Assert.Equal("Karnıyarık", recipeEntry.FoodName);
        Assert.Equal(540, recipeEntry.TotalCalories);
        Assert.Equal(75, customEntry.TotalCalories);
        Assert.Equal(615, summary.TotalCalories);
        Assert.Equal(2, summary.Entries.Count);
    }

    [Fact]
    public async Task DeleteEntryAsync_ShouldThrowForbiddenException_ForNonOwner()
    {
        // Arrange
        using var scope = new TestDbScope();
        var owner = new AppUser { Id = "owner-1", UserName = "owner@test.local", Email = "owner@test.local", FullName = "Owner" };
        var intruder = new AppUser { Id = "user-2", UserName = "intruder@test.local", Email = "intruder@test.local", FullName = "Intruder" };
        scope.Context.Users.AddRange(owner, intruder);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);
        var entry = await service.AddEntryAsync(owner.Id, new CreateCalorieLogDto
        {
            FoodName = "Mercimek Çorbası",
            Servings = 1m,
            CaloriesPerServing = 185,
            LoggedDate = new DateOnly(2026, 12, 24)
        });

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() => service.DeleteEntryAsync(intruder.Id, entry.Id));
    }

    [Fact]
    public async Task AddEntryAsync_ShouldThrowNotFoundException_WhenRecipeDoesNotExist()
    {
        // Arrange
        using var scope = new TestDbScope();
        var user = new AppUser { Id = "user-1", UserName = "u1@test.local", Email = "u1@test.local", FullName = "User 1" };
        scope.Context.Users.Add(user);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => service.AddEntryAsync(user.Id, new CreateCalorieLogDto
        {
            RecipeId = 99999,
            Servings = 1m
        }));
    }

    [Fact]
    public async Task AddEntryAsync_ShouldThrowBadRequest_WhenTotalCaloriesExceedMaxLimit()
    {
        // Arrange
        using var scope = new TestDbScope();
        var user = new AppUser { Id = "user-1", UserName = "u1@test.local", Email = "u1@test.local", FullName = "User 1" };
        scope.Context.Users.Add(user);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);

        // Act & Assert (100 servings * 20,000 kcal = 2,000,000 > 1,000,000 limit)
        await Assert.ThrowsAsync<BadRequestException>(() => service.AddEntryAsync(user.Id, new CreateCalorieLogDto
        {
            FoodName = "Aşırı Kalori",
            Servings = 100m,
            CaloriesPerServing = 20_000,
            LoggedDate = new DateOnly(2026, 12, 24)
        }));
    }
}
