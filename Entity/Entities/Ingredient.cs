namespace Entity.Entities;

/// <summary>
/// Mutfak malzemesi varlık sınıfı.
/// </summary>
public class Ingredient
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string DefaultUnit { get; set; } = "gram";
    public decimal CaloriesPer100g { get; set; }

    public ICollection<RecipeIngredient> RecipeIngredients { get; set; } = new List<RecipeIngredient>();
    public ICollection<ShoppingNotebookItem> ShoppingNotebookItems { get; set; } = new List<ShoppingNotebookItem>();
}
