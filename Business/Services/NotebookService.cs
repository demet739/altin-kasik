using Business.DTOs;
using Business.Exceptions;
using Business.Interfaces;
using DataAccess.Repositories;
using Entity.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Business.Services;

/// <summary>
/// Alışveriş ve eksik malzeme not defteri servisi.
/// </summary>
public class NotebookService : INotebookService
{
    private readonly IRepository<ShoppingNotebookItem> _notebookRepository;
    private readonly IRepository<Recipe> _recipeRepository;
    private readonly IRepository<Ingredient> _ingredientRepository;
    private readonly IValidator<CreateNotebookItemDto> _createValidator;
    private readonly IValidator<AddMissingFromRecipeDto> _addMissingValidator;

    public NotebookService(
        IRepository<ShoppingNotebookItem> notebookRepository,
        IRepository<Recipe> recipeRepository,
        IRepository<Ingredient> ingredientRepository,
        IValidator<CreateNotebookItemDto> createValidator,
        IValidator<AddMissingFromRecipeDto> addMissingValidator)
    {
        _notebookRepository = notebookRepository;
        _recipeRepository = recipeRepository;
        _ingredientRepository = ingredientRepository;
        _createValidator = createValidator;
        _addMissingValidator = addMissingValidator;
    }

    public async Task<List<ShoppingNotebookItemDto>> GetUserItemsAsync(string userId, CancellationToken ct = default)
    {
        return await _notebookRepository
            .Query(asNoTracking: true)
            .Where(i => i.UserId == userId)
            .OrderBy(i => i.IsPurchased)
            .ThenByDescending(i => i.CreatedAtUtc)
            .Select(i => new ShoppingNotebookItemDto
            {
                Id = i.Id,
                IngredientId = i.IngredientId,
                ItemName = i.ItemName,
                Quantity = i.Quantity,
                Unit = i.Unit,
                RecipeId = i.RecipeId,
                RecipeTitle = i.RecipeTitle,
                IsPurchased = i.IsPurchased,
                CreatedAtUtc = i.CreatedAtUtc
            })
            .ToListAsync(ct);
    }

    public async Task<ShoppingNotebookItemDto> AddItemAsync(string userId, CreateNotebookItemDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        if (dto.IngredientId.HasValue)
        {
            var ingredientExists = await _ingredientRepository
                .Query(asNoTracking: true)
                .AnyAsync(i => i.Id == dto.IngredientId.Value, ct);

            if (!ingredientExists)
            {
                throw new NotFoundException("Malzeme bulunamadı.");
            }
        }

        string? recipeTitle = null;
        if (dto.RecipeId.HasValue)
        {
            recipeTitle = await _recipeRepository
                .Query(asNoTracking: true)
                .Where(r => r.Id == dto.RecipeId.Value)
                .Select(r => r.Title)
                .FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("İlişkili tarif bulunamadı.");
        }

        var item = new ShoppingNotebookItem
        {
            UserId = userId,
            IngredientId = dto.IngredientId,
            ItemName = dto.ItemName.Trim(),
            Quantity = dto.Quantity,
            Unit = dto.Unit.Trim(),
            RecipeId = dto.RecipeId,
            RecipeTitle = recipeTitle,
            IsPurchased = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _notebookRepository.AddAsync(item, ct);
        await _notebookRepository.SaveChangesAsync(ct);

        return MapDto(item);
    }

    public async Task<List<ShoppingNotebookItemDto>> AddMissingFromRecipeAsync(
        string userId,
        AddMissingFromRecipeDto dto,
        CancellationToken ct = default)
    {
        await _addMissingValidator.ValidateAndThrowAsync(dto, ct);

        var recipe = await _recipeRepository
            .Query(asNoTracking: true)
            .Include(r => r.RecipeIngredients)
                .ThenInclude(ri => ri.Ingredient)
            .FirstOrDefaultAsync(r => r.Id == dto.RecipeId, ct)
            ?? throw new NotFoundException("Tarif bulunamadı.");

        if (dto.IngredientIds is { Count: 0 })
        {
            return new List<ShoppingNotebookItemDto>();
        }

        IEnumerable<RecipeIngredient> targetIngredients = recipe.RecipeIngredients;
        if (dto.IngredientIds is { Count: > 0 })
        {
            var requestedSet = dto.IngredientIds.ToHashSet();
            targetIngredients = targetIngredients.Where(ri => requestedSet.Contains(ri.IngredientId));
        }

        var existingUnpurchasedIngredientIds = (await _notebookRepository
            .Query(asNoTracking: true)
            .Where(i => i.UserId == userId && !i.IsPurchased && i.IngredientId.HasValue)
            .Select(i => i.IngredientId!.Value)
            .ToListAsync(ct))
            .ToHashSet();

        var newlyAdded = new List<ShoppingNotebookItem>();

        foreach (var ri in targetIngredients)
        {
            if (existingUnpurchasedIngredientIds.Contains(ri.IngredientId))
            {
                continue;
            }

            var item = new ShoppingNotebookItem
            {
                UserId = userId,
                IngredientId = ri.IngredientId,
                ItemName = ri.Ingredient.Name,
                Quantity = ri.Quantity,
                Unit = ri.Unit,
                RecipeId = recipe.Id,
                RecipeTitle = recipe.Title,
                IsPurchased = false,
                CreatedAtUtc = DateTime.UtcNow
            };

            await _notebookRepository.AddAsync(item, ct);
            newlyAdded.Add(item);
            existingUnpurchasedIngredientIds.Add(ri.IngredientId);
        }

        if (newlyAdded.Count > 0)
        {
            await _notebookRepository.SaveChangesAsync(ct);
        }

        return newlyAdded.Select(MapDto).ToList();
    }

    public async Task<ShoppingNotebookItemDto> TogglePurchasedAsync(string userId, int itemId, CancellationToken ct = default)
    {
        var item = await _notebookRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(i => i.Id == itemId, ct)
            ?? throw new NotFoundException("Not defteri öğesi bulunamadı.");

        if (item.UserId != userId)
        {
            throw new ForbiddenException("Bu not defteri öğesini düzenleme yetkiniz bulunmamaktadır.");
        }

        item.IsPurchased = !item.IsPurchased;
        _notebookRepository.Update(item);
        await _notebookRepository.SaveChangesAsync(ct);

        return MapDto(item);
    }

    public async Task DeleteItemAsync(string userId, int itemId, CancellationToken ct = default)
    {
        var item = await _notebookRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(i => i.Id == itemId, ct)
            ?? throw new NotFoundException("Silinecek not defteri öğesi bulunamadı.");

        if (item.UserId != userId)
        {
            throw new ForbiddenException("Bu not defteri öğesini silme yetkiniz bulunmamaktadır.");
        }

        _notebookRepository.Delete(item);
        await _notebookRepository.SaveChangesAsync(ct);
    }

    private static ShoppingNotebookItemDto MapDto(ShoppingNotebookItem item) => new()
    {
        Id = item.Id,
        IngredientId = item.IngredientId,
        ItemName = item.ItemName,
        Quantity = item.Quantity,
        Unit = item.Unit,
        RecipeId = item.RecipeId,
        RecipeTitle = item.RecipeTitle,
        IsPurchased = item.IsPurchased,
        CreatedAtUtc = item.CreatedAtUtc
    };
}
