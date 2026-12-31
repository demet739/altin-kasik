using Business.DTOs;

namespace Business.Interfaces;

/// <summary>
/// Malzeme yönetimi servisi arayüzü.
/// </summary>
public interface IIngredientService
{
    Task<List<IngredientDto>> GetAllAsync(string? search = null, CancellationToken ct = default);
    Task<IngredientDto> CreateAsync(CreateOrUpdateIngredientDto dto, CancellationToken ct = default);
    Task<IngredientDto> UpdateAsync(int id, CreateOrUpdateIngredientDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
