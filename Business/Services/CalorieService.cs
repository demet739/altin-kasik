using Business.DTOs;
using Business.Exceptions;
using Business.Interfaces;
using DataAccess.Repositories;
using Entity.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Business.Services;

/// <summary>
/// Günlük kalori takip servisi.
/// </summary>
public class CalorieService : ICalorieService
{
    private readonly IRepository<CalorieLogEntry> _calorieRepository;
    private readonly IRepository<Recipe> _recipeRepository;
    private readonly IValidator<CreateCalorieLogDto> _validator;

    public CalorieService(
        IRepository<CalorieLogEntry> calorieRepository,
        IRepository<Recipe> recipeRepository,
        IValidator<CreateCalorieLogDto> validator)
    {
        _calorieRepository = calorieRepository;
        _recipeRepository = recipeRepository;
        _validator = validator;
    }

    public async Task<DailyCalorieSummaryDto> GetDailySummaryAsync(string userId, DateOnly? date, CancellationToken ct = default)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.Today);

        var entries = await _calorieRepository
            .Query(asNoTracking: true)
            .Where(c => c.UserId == userId && c.LoggedDate == targetDate)
            .OrderByDescending(c => c.CreatedAtUtc)
            .Select(c => new CalorieLogEntryDto
            {
                Id = c.Id,
                RecipeId = c.RecipeId,
                FoodName = c.FoodName,
                Servings = c.Servings,
                CaloriesPerServing = c.CaloriesPerServing,
                TotalCalories = c.TotalCalories,
                LoggedDate = c.LoggedDate,
                CreatedAtUtc = c.CreatedAtUtc
            })
            .ToListAsync(ct);

        return new DailyCalorieSummaryDto
        {
            Date = targetDate,
            TotalCalories = entries.Sum(e => e.TotalCalories),
            Entries = entries
        };
    }

    public async Task<CalorieLogEntryDto> AddEntryAsync(string userId, CreateCalorieLogDto dto, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(dto, ct);

        string foodName;
        int caloriesPerServing;

        if (dto.RecipeId.HasValue)
        {
            var recipe = await _recipeRepository
                .Query(asNoTracking: true)
                .FirstOrDefaultAsync(r => r.Id == dto.RecipeId.Value, ct)
                ?? throw new NotFoundException("Kalori kaydı eklenecek tarif bulunamadı.");

            foodName = string.IsNullOrWhiteSpace(dto.FoodName) ? recipe.Title : dto.FoodName.Trim();
            caloriesPerServing = dto.CaloriesPerServing ?? recipe.CaloriesPerServing;
        }
        else
        {
            foodName = dto.FoodName!.Trim();
            caloriesPerServing = dto.CaloriesPerServing!.Value;
        }

        var rawTotal = Math.Round(dto.Servings * caloriesPerServing, 0, MidpointRounding.AwayFromZero);
        if (rawTotal > 1_000_000m)
        {
            throw new BadRequestException("Toplam kalori değeri 1.000.000 değerini aşamaz.");
        }

        var totalCalories = (int)rawTotal;
        var loggedDate = dto.LoggedDate ?? DateOnly.FromDateTime(DateTime.Today);

        var entry = new CalorieLogEntry
        {
            UserId = userId,
            RecipeId = dto.RecipeId,
            FoodName = foodName,
            Servings = dto.Servings,
            CaloriesPerServing = caloriesPerServing,
            TotalCalories = totalCalories,
            LoggedDate = loggedDate,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _calorieRepository.AddAsync(entry, ct);
        await _calorieRepository.SaveChangesAsync(ct);

        return new CalorieLogEntryDto
        {
            Id = entry.Id,
            RecipeId = entry.RecipeId,
            FoodName = entry.FoodName,
            Servings = entry.Servings,
            CaloriesPerServing = entry.CaloriesPerServing,
            TotalCalories = entry.TotalCalories,
            LoggedDate = entry.LoggedDate,
            CreatedAtUtc = entry.CreatedAtUtc
        };
    }

    public async Task DeleteEntryAsync(string userId, int entryId, CancellationToken ct = default)
    {
        var entry = await _calorieRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(c => c.Id == entryId, ct)
            ?? throw new NotFoundException("Silinecek kalori kaydı bulunamadı.");

        if (entry.UserId != userId)
        {
            throw new ForbiddenException("Bu kalori kaydını silme yetkiniz bulunmamaktadır.");
        }

        _calorieRepository.Delete(entry);
        await _calorieRepository.SaveChangesAsync(ct);
    }
}
