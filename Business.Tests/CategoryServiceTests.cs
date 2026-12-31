using Business.DTOs;
using Business.Exceptions;
using Business.Services;
using Business.Validators;
using DataAccess.Repositories;
using Entity.Entities;

namespace Business.Tests;

public class CategoryServiceTests
{
    private static CategoryService CreateService(TestDbScope scope)
    {
        return new CategoryService(
            new Repository<Category>(scope.Context),
            new Repository<Recipe>(scope.Context),
            new CreateOrUpdateCategoryDtoValidator());
    }

    [Fact]
    public async Task CreateAsync_ShouldAssignUniqueFallbackSlugs_ForPunctuationOnlyNames()
    {
        // Arrange
        using var scope = new TestDbScope();
        var service = CreateService(scope);

        // Act
        var first = await service.CreateAsync(new CreateOrUpdateCategoryDto { Name = "!!!", Description = "İlk" });
        var second = await service.CreateAsync(new CreateOrUpdateCategoryDto { Name = "???", Description = "İkinci" });

        // Assert
        Assert.Equal("kategori", first.Slug);
        Assert.Equal("kategori-2", second.Slug);
    }

    [Fact]
    public async Task CreateAsync_ShouldThrowConflictException_WhenNameAlreadyExists()
    {
        // Arrange
        using var scope = new TestDbScope();
        var service = CreateService(scope);
        await service.CreateAsync(new CreateOrUpdateCategoryDto { Name = "!!!" });

        // Act & Assert
        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(new CreateOrUpdateCategoryDto { Name = "!!!" }));
    }
}
