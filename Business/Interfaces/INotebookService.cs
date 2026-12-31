using Business.DTOs;

namespace Business.Interfaces;

/// <summary>
/// Alışveriş ve eksik malzeme not defteri servisi arayüzü.
/// </summary>
public interface INotebookService
{
    Task<List<ShoppingNotebookItemDto>> GetUserItemsAsync(string userId, CancellationToken ct = default);
    Task<ShoppingNotebookItemDto> AddItemAsync(string userId, CreateNotebookItemDto dto, CancellationToken ct = default);
    Task<List<ShoppingNotebookItemDto>> AddMissingFromRecipeAsync(string userId, AddMissingFromRecipeDto dto, CancellationToken ct = default);
    Task<ShoppingNotebookItemDto> TogglePurchasedAsync(string userId, int itemId, CancellationToken ct = default);
    Task DeleteItemAsync(string userId, int itemId, CancellationToken ct = default);
}
