using Business.DTOs;

namespace Business.Interfaces;

/// <summary>
/// Kullanıcı favori tarifleri servisi arayüzü.
/// </summary>
public interface IFavoriteService
{
    Task<List<RecipeSummaryDto>> GetUserFavoritesAsync(string userId, CancellationToken ct = default);
    Task<FavoriteStatusDto> AddFavoriteAsync(string userId, int recipeId, CancellationToken ct = default);
    Task RemoveFavoriteAsync(string userId, int recipeId, CancellationToken ct = default);
}
