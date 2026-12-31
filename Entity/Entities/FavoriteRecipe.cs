namespace Entity.Entities;

/// <summary>
/// Kullanıcının favori tarif kaydı.
/// </summary>
public class FavoriteRecipe
{
    public string UserId { get; set; } = string.Empty;
    public int RecipeId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public AppUser User { get; set; } = null!;
    public Recipe Recipe { get; set; } = null!;
}
