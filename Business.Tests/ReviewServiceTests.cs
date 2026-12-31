using Business.DTOs;
using Business.Exceptions;
using Business.Services;
using Business.Validators;
using DataAccess.Repositories;
using Entity.Entities;

namespace Business.Tests;

public class ReviewServiceTests
{
    private static ReviewService CreateService(TestDbScope scope)
    {
        return new ReviewService(
            new Repository<RecipeReview>(scope.Context),
            new Repository<Recipe>(scope.Context),
            new CreateReviewDtoValidator());
    }

    [Fact]
    public async Task DeleteReviewAsync_ShouldThrowForbiddenException_ForNonOwnerNonAdmin()
    {
        // Arrange
        using var scope = new TestDbScope();
        var owner = new AppUser { Id = "owner-1", UserName = "owner@test.local", Email = "owner@test.local", FullName = "Owner" };
        var intruder = new AppUser { Id = "user-2", UserName = "intruder@test.local", Email = "intruder@test.local", FullName = "Intruder" };
        var category = new Category { Name = "Çorbalar", Slug = "corbalar" };
        scope.Context.Users.AddRange(owner, intruder);
        scope.Context.Categories.Add(category);
        await scope.Context.SaveChangesAsync();

        var recipe = new Recipe
        {
            Title = "Ezogelin Çorbası",
            Slug = "ezogelin-corbasi",
            Description = "Lezzetli çorba",
            Instructions = "Pişirin.",
            CategoryId = category.Id,
            Servings = 4,
            CaloriesPerServing = 210
        };
        scope.Context.Recipes.Add(recipe);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);
        var review = await service.AddReviewAsync(recipe.Id, owner.Id, new CreateReviewDto
        {
            Rating = 5,
            Comment = "Çok beğendim."
        });

        // Act & Assert
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.DeleteReviewAsync(recipe.Id, review.Id, intruder.Id, isAdmin: false));
    }

    [Fact]
    public async Task DeleteReviewAsync_ShouldAllowAdminToDeleteAnotherUsersReview()
    {
        // Arrange
        using var scope = new TestDbScope();
        var owner = new AppUser { Id = "owner-1", UserName = "owner@test.local", Email = "owner@test.local", FullName = "Owner" };
        var admin = new AppUser { Id = "admin-1", UserName = "admin@test.local", Email = "admin@test.local", FullName = "Admin" };
        var category = new Category { Name = "Tatlılar", Slug = "tatlilar" };
        scope.Context.Users.AddRange(owner, admin);
        scope.Context.Categories.Add(category);
        await scope.Context.SaveChangesAsync();

        var recipe = new Recipe
        {
            Title = "Fırın Sütlaç",
            Slug = "firin-sutlac",
            Description = "Sütlü tatlı",
            Instructions = "Fırınlayın.",
            CategoryId = category.Id,
            Servings = 6,
            CaloriesPerServing = 265
        };
        scope.Context.Recipes.Add(recipe);
        await scope.Context.SaveChangesAsync();

        var service = CreateService(scope);
        var review = await service.AddReviewAsync(recipe.Id, owner.Id, new CreateReviewDto
        {
            Rating = 4,
            Comment = "Güzel."
        });

        // Act
        await service.DeleteReviewAsync(recipe.Id, review.Id, admin.Id, isAdmin: true);
        var remaining = await service.GetByRecipeIdAsync(recipe.Id);

        // Assert
        Assert.Empty(remaining);
    }
}
