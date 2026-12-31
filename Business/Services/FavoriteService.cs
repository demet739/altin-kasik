using Business.DTOs;
using Business.Exceptions;
using Business.Interfaces;
using DataAccess.Repositories;
using Entity.Entities;
using Microsoft.EntityFrameworkCore;

namespace Business.Services;

/// <summary>
/// Kullanıcı favori tarifler servisi.
/// </summary>
public class FavoriteService : IFavoriteService
{
    private readonly IRepository<FavoriteRecipe> _favoriteRepository;
    private readonly IRepository<Recipe> _recipeRepository;

    public FavoriteService(
        IRepository<FavoriteRecipe> favoriteRepository,
        IRepository<Recipe> recipeRepository)
    {
        _favoriteRepository = favoriteRepository;
        _recipeRepository = recipeRepository;
    }

    public async Task<List<RecipeSummaryDto>> GetUserFavoritesAsync(string userId, CancellationToken ct = default)
    {
        return await _favoriteRepository
            .Query(asNoTracking: true)
            .Where(f => f.UserId == userId && f.Recipe.IsApproved && f.Recipe.ApprovalStatus == RecipeApprovalStatus.Approved)
            .OrderByDescending(f => f.CreatedAtUtc)
            .Select(f => new RecipeSummaryDto
            {
                Id = f.Recipe.Id,
                Title = f.Recipe.Title,
                Slug = f.Recipe.Slug,
                Description = f.Recipe.Description,
                CategoryId = f.Recipe.CategoryId,
                CategoryName = f.Recipe.Category.Name,
                PrepTimeMinutes = f.Recipe.PrepTimeMinutes,
                CookTimeMinutes = f.Recipe.CookTimeMinutes,
                Servings = f.Recipe.Servings,
                CaloriesPerServing = f.Recipe.CaloriesPerServing,
                ImageUrl = f.Recipe.ImageUrl,
                AverageRating = f.Recipe.Reviews.Any()
                    ? Math.Round(f.Recipe.Reviews.Average(r => r.Rating), 1)
                    : 0.0,
                ReviewCount = f.Recipe.Reviews.Count,
                IsFavorite = true,
                IsApproved = f.Recipe.IsApproved,
                ApprovalStatus = f.Recipe.ApprovalStatus.ToString(),
                ApprovalStatusLabel = "Onaylandı",
                CreatedByUserId = f.Recipe.CreatedByUserId,
                CreatedByUserName = f.Recipe.CreatedByUser != null ? f.Recipe.CreatedByUser.FullName : null,
                CreatedAtUtc = f.Recipe.CreatedAtUtc,
                ReviewedAtUtc = f.Recipe.ReviewedAtUtc
            })
            .ToListAsync(ct);
    }

    public async Task<FavoriteStatusDto> AddFavoriteAsync(string userId, int recipeId, CancellationToken ct = default)
    {
        var recipeExists = await _recipeRepository
            .Query(asNoTracking: true)
            .AnyAsync(r => r.Id == recipeId && r.IsApproved && r.ApprovalStatus == RecipeApprovalStatus.Approved, ct);

        if (!recipeExists)
        {
            throw new NotFoundException("Favorilere eklenecek tarif bulunamadı.");
        }

        var exists = await _favoriteRepository
            .Query(asNoTracking: true)
            .AnyAsync(f => f.UserId == userId && f.RecipeId == recipeId, ct);

        if (!exists)
        {
            await _favoriteRepository.AddAsync(new FavoriteRecipe
            {
                UserId = userId,
                RecipeId = recipeId,
                CreatedAtUtc = DateTime.UtcNow
            }, ct);
            await _favoriteRepository.SaveChangesAsync(ct);
        }

        return new FavoriteStatusDto
        {
            RecipeId = recipeId,
            IsFavorite = true
        };
    }

    public async Task RemoveFavoriteAsync(string userId, int recipeId, CancellationToken ct = default)
    {
        var favorite = await _favoriteRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(f => f.UserId == userId && f.RecipeId == recipeId, ct);

        if (favorite is not null)
        {
            _favoriteRepository.Delete(favorite);
            await _favoriteRepository.SaveChangesAsync(ct);
        }
    }
}
