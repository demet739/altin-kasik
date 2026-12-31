using Entity.Entities;

namespace Business.Interfaces;

/// <summary>
/// Otomatik tarif inceleme sonucu.
/// </summary>
public sealed record RecipeModerationResult(bool IsApproved, string Reason);

/// <summary>
/// Kullanıcıların önerdiği bekleyen tarifleri kalite ve anlamsallık açısından otomatik inceleyen servis.
/// </summary>
public interface IRecipeModerationService
{
    RecipeModerationResult Evaluate(Recipe recipe);
    Task<int> ProcessPendingRecipesAsync(CancellationToken ct = default);
}
