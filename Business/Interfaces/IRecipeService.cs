using Business.DTOs;

namespace Business.Interfaces;

/// <summary>
/// Tarif kataloğu, arama, eşleştirme ve yönetim servisi arayüzü.
/// </summary>
public interface IRecipeService
{
    Task<PagedResultDto<RecipeSummaryDto>> GetPagedAsync(
        int? categoryId,
        string? search,
        int page,
        int pageSize,
        string? currentUserId,
        CancellationToken ct = default);

    Task<RecipeDetailDto> GetByIdAsync(
        int id,
        string? currentUserId,
        bool isAdmin = false,
        CancellationToken ct = default);

    Task<List<RecipeMatchDto>> MatchRecipesAsync(
        RecipeMatchRequestDto dto,
        string? currentUserId,
        CancellationToken ct = default);

    Task<RecipeDetailDto> CreateAsync(
        CreateOrUpdateRecipeDto dto,
        string? adminUserId = null,
        CancellationToken ct = default);

    Task<RecipeDetailDto> SubmitByUserAsync(
        string userId,
        CreateOrUpdateRecipeDto dto,
        CancellationToken ct = default);

    Task<RecipeDetailDto> UpdateByUserAsync(
        int id,
        string userId,
        CreateOrUpdateRecipeDto dto,
        CancellationToken ct = default);

    Task<List<RecipeSummaryDto>> GetMyRecipesAsync(
        string userId,
        CancellationToken ct = default);

    Task<List<RecipeSummaryDto>> GetPendingRecipesAsync(
        CancellationToken ct = default);

    Task<RecipeDetailDto> ApproveAsync(
        int id,
        CancellationToken ct = default);

    Task<RecipeDetailDto> RejectAsync(
        int id,
        CancellationToken ct = default);

    Task<RecipeDetailDto> UpdateAsync(
        int id,
        CreateOrUpdateRecipeDto dto,
        CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}
