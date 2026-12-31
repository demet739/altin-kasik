using Business.DTOs;

namespace Business.Interfaces;

/// <summary>
/// Kategori yönetimi servisi arayüzü.
/// </summary>
public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync(CancellationToken ct = default);
    Task<CategoryDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<CategoryDto> CreateAsync(CreateOrUpdateCategoryDto dto, CancellationToken ct = default);
    Task<CategoryDto> UpdateAsync(int id, CreateOrUpdateCategoryDto dto, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
