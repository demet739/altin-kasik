using Microsoft.AspNetCore.Identity;

namespace Entity.Entities;

/// <summary>
/// Uygulama kullanıcısı varlık sınıfı.
/// </summary>
public class AppUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<Recipe> CreatedRecipes { get; set; } = new List<Recipe>();
    public ICollection<RecipeReview> Reviews { get; set; } = new List<RecipeReview>();
    public ICollection<FavoriteRecipe> Favorites { get; set; } = new List<FavoriteRecipe>();
    public ICollection<ShoppingNotebookItem> ShoppingNotebookItems { get; set; } = new List<ShoppingNotebookItem>();
    public ICollection<CalorieLogEntry> CalorieLogEntries { get; set; } = new List<CalorieLogEntry>();
}
