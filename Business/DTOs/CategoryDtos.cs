namespace Business.DTOs;

/// <summary>
/// Kategori yanıt DTO'su.
/// </summary>
public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int RecipeCount { get; set; }
}

/// <summary>
/// Kategori oluşturma ve güncelleme isteği DTO'su.
/// </summary>
public class CreateOrUpdateCategoryDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
