namespace Business.DTOs;

/// <summary>
/// Tarif yorumu yanıt DTO'su.
/// </summary>
public class ReviewDto
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserFullName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>
/// Yeni tarif yorumu oluşturma DTO'su.
/// </summary>
public class CreateReviewDto
{
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
}
