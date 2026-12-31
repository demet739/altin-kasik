namespace Entity.Entities;

/// <summary>
/// Tarif değerlendirme puan ve yorum varlık sınıfı.
/// </summary>
public class RecipeReview
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Recipe Recipe { get; set; } = null!;
    public AppUser User { get; set; } = null!;
}
