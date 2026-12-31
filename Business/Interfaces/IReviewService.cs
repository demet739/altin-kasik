using Business.DTOs;

namespace Business.Interfaces;

/// <summary>
/// Tarif puan ve yorum servisi arayüzü.
/// </summary>
public interface IReviewService
{
    Task<List<ReviewDto>> GetByRecipeIdAsync(int recipeId, CancellationToken ct = default);
    Task<ReviewDto> AddReviewAsync(int recipeId, string userId, CreateReviewDto dto, CancellationToken ct = default);
    Task DeleteReviewAsync(int recipeId, int reviewId, string userId, bool isAdmin, CancellationToken ct = default);
}
