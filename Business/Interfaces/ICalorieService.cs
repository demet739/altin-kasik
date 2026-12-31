using Business.DTOs;

namespace Business.Interfaces;

/// <summary>
/// Günlük kalori takip servisi arayüzü.
/// </summary>
public interface ICalorieService
{
    Task<DailyCalorieSummaryDto> GetDailySummaryAsync(string userId, DateOnly? date, CancellationToken ct = default);
    Task<CalorieLogEntryDto> AddEntryAsync(string userId, CreateCalorieLogDto dto, CancellationToken ct = default);
    Task DeleteEntryAsync(string userId, int entryId, CancellationToken ct = default);
}
