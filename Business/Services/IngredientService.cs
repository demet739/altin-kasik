using Business.DTOs;
using Business.Exceptions;
using Business.Helpers;
using Business.Interfaces;
using DataAccess.Repositories;
using Entity.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Business.Services;

/// <summary>
/// Malzeme iş mantığı servisi.
/// </summary>
public class IngredientService : IIngredientService
{
    private readonly IRepository<Ingredient> _ingredientRepository;
    private readonly IRepository<RecipeIngredient> _recipeIngredientRepository;
    private readonly IValidator<CreateOrUpdateIngredientDto> _validator;

    public IngredientService(
        IRepository<Ingredient> ingredientRepository,
        IRepository<RecipeIngredient> recipeIngredientRepository,
        IValidator<CreateOrUpdateIngredientDto> validator)
    {
        _ingredientRepository = ingredientRepository;
        _recipeIngredientRepository = recipeIngredientRepository;
        _validator = validator;
    }

    public async Task<List<IngredientDto>> GetAllAsync(string? search = null, CancellationToken ct = default)
    {
        var query = _ingredientRepository.Query(asNoTracking: true);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = SlugHelper.NormalizeTurkish(search);
            query = query.Where(i => i.NormalizedName.Contains(normalizedSearch));
        }

        return await query
            .OrderBy(i => i.Name)
            .Select(i => new IngredientDto
            {
                Id = i.Id,
                Name = i.Name,
                DefaultUnit = i.DefaultUnit,
                CaloriesPer100g = i.CaloriesPer100g
            })
            .ToListAsync(ct);
    }

    public async Task<IngredientDto> CreateAsync(CreateOrUpdateIngredientDto dto, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(dto, ct);

        var name = dto.Name.Trim();
        var normalized = SlugHelper.NormalizeTurkish(name);

        var exists = await _ingredientRepository
            .Query(asNoTracking: true)
            .AnyAsync(i => i.NormalizedName == normalized || i.Name == name, ct);

        if (exists)
        {
            throw new ConflictException("Bu isimde bir malzeme zaten mevcut.");
        }

        var ingredient = new Ingredient
        {
            Name = name,
            NormalizedName = normalized,
            DefaultUnit = dto.DefaultUnit.Trim(),
            CaloriesPer100g = dto.CaloriesPer100g
        };

        await _ingredientRepository.AddAsync(ingredient, ct);
        await _ingredientRepository.SaveChangesAsync(ct);

        return new IngredientDto
        {
            Id = ingredient.Id,
            Name = ingredient.Name,
            DefaultUnit = ingredient.DefaultUnit,
            CaloriesPer100g = ingredient.CaloriesPer100g
        };
    }

    public async Task<IngredientDto> UpdateAsync(int id, CreateOrUpdateIngredientDto dto, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(dto, ct);

        var ingredient = await _ingredientRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException("Güncellenecek malzeme bulunamadı.");

        var name = dto.Name.Trim();
        var normalized = SlugHelper.NormalizeTurkish(name);

        var duplicate = await _ingredientRepository
            .Query(asNoTracking: true)
            .AnyAsync(i => i.Id != id && (i.NormalizedName == normalized || i.Name == name), ct);

        if (duplicate)
        {
            throw new ConflictException("Bu isimde başka bir malzeme zaten mevcut.");
        }

        ingredient.Name = name;
        ingredient.NormalizedName = normalized;
        ingredient.DefaultUnit = dto.DefaultUnit.Trim();
        ingredient.CaloriesPer100g = dto.CaloriesPer100g;

        _ingredientRepository.Update(ingredient);
        await _ingredientRepository.SaveChangesAsync(ct);

        return new IngredientDto
        {
            Id = ingredient.Id,
            Name = ingredient.Name,
            DefaultUnit = ingredient.DefaultUnit,
            CaloriesPer100g = ingredient.CaloriesPer100g
        };
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var ingredient = await _ingredientRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException("Silinecek malzeme bulunamadı.");

        var isInUse = await _recipeIngredientRepository
            .Query(asNoTracking: true)
            .AnyAsync(ri => ri.IngredientId == id, ct);

        if (isInUse)
        {
            throw new ConflictException("Bu malzeme bir veya daha fazla tarifte kullanıldığı için silinemez.");
        }

        _ingredientRepository.Delete(ingredient);
        await _ingredientRepository.SaveChangesAsync(ct);
    }
}
