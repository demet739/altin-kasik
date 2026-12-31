using System.Globalization;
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
/// Tarif kataloğu, arama, dolap eşleştirme ve yönetim servisi.
/// </summary>
public class RecipeService : IRecipeService
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IRepository<Recipe> _recipeRepository;
    private readonly IRepository<Category> _categoryRepository;
    private readonly IRepository<Ingredient> _ingredientRepository;
    private readonly IRepository<RecipeIngredient> _recipeIngredientRepository;
    private readonly IRepository<FavoriteRecipe> _favoriteRepository;
    private readonly IValidator<CreateOrUpdateRecipeDto> _recipeValidator;
    private readonly IValidator<RecipeMatchRequestDto> _matchValidator;

    public RecipeService(
        IRepository<Recipe> recipeRepository,
        IRepository<Category> categoryRepository,
        IRepository<Ingredient> ingredientRepository,
        IRepository<RecipeIngredient> recipeIngredientRepository,
        IRepository<FavoriteRecipe> favoriteRepository,
        IValidator<CreateOrUpdateRecipeDto> recipeValidator,
        IValidator<RecipeMatchRequestDto> matchValidator)
    {
        _recipeRepository = recipeRepository;
        _categoryRepository = categoryRepository;
        _ingredientRepository = ingredientRepository;
        _recipeIngredientRepository = recipeIngredientRepository;
        _favoriteRepository = favoriteRepository;
        _recipeValidator = recipeValidator;
        _matchValidator = matchValidator;
    }

    public async Task<PagedResultDto<RecipeSummaryDto>> GetPagedAsync(
        int? categoryId,
        string? search,
        int page,
        int pageSize,
        string? currentUserId,
        CancellationToken ct = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 12 : pageSize;

        var query = _recipeRepository
            .Query(asNoTracking: true)
            .Include(r => r.Category)
            .Include(r => r.CreatedByUser)
            .Include(r => r.Reviews)
            .Include(r => r.RecipeIngredients)
                .ThenInclude(ri => ri.Ingredient)
            .Where(r => r.IsApproved && r.ApprovalStatus == RecipeApprovalStatus.Approved)
            .AsQueryable();

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(r => r.CategoryId == categoryId.Value);
        }

        var recipes = await query
            .OrderBy(r => r.Title)
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            recipes = recipes
                .Where(r =>
                    TrCulture.CompareInfo.IndexOf(r.Title, term, CompareOptions.IgnoreCase) >= 0 ||
                    TrCulture.CompareInfo.IndexOf(r.Description, term, CompareOptions.IgnoreCase) >= 0 ||
                    r.RecipeIngredients.Any(ri =>
                        TrCulture.CompareInfo.IndexOf(ri.Ingredient.Name, term, CompareOptions.IgnoreCase) >= 0))
                .ToList();
        }

        var favoriteIds = await GetUserFavoriteRecipeIdsAsync(currentUserId, ct);
        var totalCount = recipes.Count;
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        var pagedItems = recipes
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => MapSummary(r, favoriteIds.Contains(r.Id)))
            .ToList();

        return new PagedResultDto<RecipeSummaryDto>
        {
            Items = pagedItems,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    public async Task<RecipeDetailDto> GetByIdAsync(
        int id,
        string? currentUserId,
        bool isAdmin = false,
        CancellationToken ct = default)
    {
        var recipe = await _recipeRepository
            .Query(asNoTracking: true)
            .Include(r => r.Category)
            .Include(r => r.CreatedByUser)
            .Include(r => r.RecipeIngredients)
                .ThenInclude(ri => ri.Ingredient)
            .Include(r => r.Reviews)
                .ThenInclude(rr => rr.User)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Tarif bulunamadı.");

        var isPublished = recipe.IsApproved && recipe.ApprovalStatus == RecipeApprovalStatus.Approved;
        var isOwner = !string.IsNullOrWhiteSpace(currentUserId) && recipe.CreatedByUserId == currentUserId;
        if (!isPublished && !isAdmin && !isOwner)
        {
            throw new NotFoundException("Tarif bulunamadı.");
        }

        var isFavorite = !string.IsNullOrWhiteSpace(currentUserId) &&
            await _favoriteRepository
                .Query(asNoTracking: true)
                .AnyAsync(f => f.UserId == currentUserId && f.RecipeId == id, ct);

        return MapDetail(recipe, isFavorite);
    }

    public async Task<List<RecipeMatchDto>> MatchRecipesAsync(
        RecipeMatchRequestDto dto,
        string? currentUserId,
        CancellationToken ct = default)
    {
        await _matchValidator.ValidateAndThrowAsync(dto, ct);

        var selectedIds = dto.IngredientIds.ToHashSet();
        var favoriteIds = await GetUserFavoriteRecipeIdsAsync(currentUserId, ct);

        var recipes = await _recipeRepository
            .Query(asNoTracking: true)
            .Include(r => r.Category)
            .Include(r => r.CreatedByUser)
            .Include(r => r.Reviews)
            .Include(r => r.RecipeIngredients)
                .ThenInclude(ri => ri.Ingredient)
            .Where(r => r.IsApproved && r.ApprovalStatus == RecipeApprovalStatus.Approved)
            .ToListAsync(ct);

        var results = new List<RecipeMatchDto>();

        foreach (var recipe in recipes)
        {
            var totalCount = recipe.RecipeIngredients.Count;
            if (totalCount == 0)
            {
                continue;
            }

            var matched = new List<RecipeIngredientDto>();
            var missing = new List<RecipeIngredientDto>();

            foreach (var ri in recipe.RecipeIngredients.OrderBy(x => x.Ingredient.Name))
            {
                var itemDto = new RecipeIngredientDto
                {
                    IngredientId = ri.IngredientId,
                    IngredientName = ri.Ingredient.Name,
                    Quantity = ri.Quantity,
                    Unit = ri.Unit,
                    Notes = ri.Notes
                };

                if (selectedIds.Contains(ri.IngredientId))
                {
                    matched.Add(itemDto);
                }
                else
                {
                    missing.Add(itemDto);
                }
            }

            if (matched.Count == 0)
            {
                continue;
            }

            var matchPercentage = Math.Round((decimal)matched.Count * 100m / totalCount, 1, MidpointRounding.AwayFromZero);

            results.Add(new RecipeMatchDto
            {
                Recipe = MapSummary(recipe, favoriteIds.Contains(recipe.Id)),
                MatchPercentage = matchPercentage,
                MatchedCount = matched.Count,
                TotalIngredientsCount = totalCount,
                MatchedIngredients = matched,
                MissingIngredients = missing
            });
        }

        return results
            .OrderByDescending(r => r.MatchPercentage)
            .ThenByDescending(r => r.MatchedCount)
            .ThenBy(r => r.MissingIngredients.Count)
            .ThenBy(r => r.Recipe.Title)
            .ToList();
    }

    public async Task<RecipeDetailDto> CreateAsync(
        CreateOrUpdateRecipeDto dto,
        string? adminUserId = null,
        CancellationToken ct = default)
    {
        await _recipeValidator.ValidateAndThrowAsync(dto, ct);
        await EnsureCategoryExistsAsync(dto.CategoryId, ct);
        var resolvedIngredients = await ResolveAndEnsureIngredientsAsync(dto.Ingredients, ct);

        var slug = await GenerateUniqueSlugAsync(dto.Title, null, ct);

        var now = DateTime.UtcNow;
        var recipe = new Recipe
        {
            Title = dto.Title.Trim(),
            Slug = slug,
            Description = dto.Description.Trim(),
            Instructions = dto.Instructions.Trim(),
            PrepTimeMinutes = dto.PrepTimeMinutes,
            CookTimeMinutes = dto.CookTimeMinutes,
            Servings = dto.Servings,
            CaloriesPerServing = dto.CaloriesPerServing,
            ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl.Trim(),
            CategoryId = dto.CategoryId,
            CreatedByUserId = adminUserId,
            IsApproved = true,
            ApprovalStatus = RecipeApprovalStatus.Approved,
            CreatedAtUtc = now,
            ReviewedAtUtc = now,
            ReviewNote = "Yönetici tarafından eklendi ve yayınlandı."
        };

        foreach (var item in resolvedIngredients)
        {
            recipe.RecipeIngredients.Add(new RecipeIngredient
            {
                IngredientId = item.IngredientId,
                Quantity = item.Quantity,
                Unit = item.Unit,
                Notes = item.Notes
            });
        }

        await _recipeRepository.AddAsync(recipe, ct);
        await _recipeRepository.SaveChangesAsync(ct);

        return await GetByIdAsync(recipe.Id, adminUserId, isAdmin: true, ct);
    }

    public async Task<RecipeDetailDto> SubmitByUserAsync(
        string userId,
        CreateOrUpdateRecipeDto dto,
        CancellationToken ct = default)
    {
        await _recipeValidator.ValidateAndThrowAsync(dto, ct);
        await EnsureCategoryExistsAsync(dto.CategoryId, ct);
        var resolvedIngredients = await ResolveAndEnsureIngredientsAsync(dto.Ingredients, ct);

        var slug = await GenerateUniqueSlugAsync(dto.Title, null, ct);

        var recipe = new Recipe
        {
            Title = dto.Title.Trim(),
            Slug = slug,
            Description = dto.Description.Trim(),
            Instructions = dto.Instructions.Trim(),
            PrepTimeMinutes = dto.PrepTimeMinutes,
            CookTimeMinutes = dto.CookTimeMinutes,
            Servings = dto.Servings,
            CaloriesPerServing = dto.CaloriesPerServing,
            ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl.Trim(),
            CategoryId = dto.CategoryId,
            CreatedByUserId = userId,
            IsApproved = false,
            ApprovalStatus = RecipeApprovalStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            ReviewedAtUtc = null,
            ReviewNote = "Otomatik inceleme bekliyor (yaklaşık 1 dakika içinde değerlendirilecektir)."
        };

        foreach (var item in resolvedIngredients)
        {
            recipe.RecipeIngredients.Add(new RecipeIngredient
            {
                IngredientId = item.IngredientId,
                Quantity = item.Quantity,
                Unit = item.Unit,
                Notes = item.Notes
            });
        }

        await _recipeRepository.AddAsync(recipe, ct);
        await _recipeRepository.SaveChangesAsync(ct);

        return await GetByIdAsync(recipe.Id, userId, isAdmin: false, ct);
    }

    public async Task<RecipeDetailDto> UpdateByUserAsync(
        int id,
        string userId,
        CreateOrUpdateRecipeDto dto,
        CancellationToken ct = default)
    {
        await _recipeValidator.ValidateAndThrowAsync(dto, ct);

        var recipe = await _recipeRepository
            .Query(asNoTracking: false)
            .Include(r => r.RecipeIngredients)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Düzenlenecek tarif bulunamadı.");

        if (recipe.CreatedByUserId != userId)
        {
            throw new ForbiddenException("Bu tarifi düzenleme yetkiniz bulunmamaktadır.");
        }

        await EnsureCategoryExistsAsync(dto.CategoryId, ct);
        var resolvedIngredients = await ResolveAndEnsureIngredientsAsync(dto.Ingredients, ct);

        recipe.Title = dto.Title.Trim();
        recipe.Slug = await GenerateUniqueSlugAsync(dto.Title, id, ct);
        recipe.Description = dto.Description.Trim();
        recipe.Instructions = dto.Instructions.Trim();
        recipe.PrepTimeMinutes = dto.PrepTimeMinutes;
        recipe.CookTimeMinutes = dto.CookTimeMinutes;
        recipe.Servings = dto.Servings;
        recipe.CaloriesPerServing = dto.CaloriesPerServing;
        recipe.ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl.Trim();
        recipe.CategoryId = dto.CategoryId;
        recipe.IsApproved = false;
        recipe.ApprovalStatus = RecipeApprovalStatus.Pending;
        recipe.CreatedAtUtc = DateTime.UtcNow;
        recipe.ReviewedAtUtc = null;
        recipe.ReviewNote = "Düzenlendi; yeniden otomatik inceleme bekliyor (yaklaşık 1 dakika içinde değerlendirilecektir).";

        foreach (var existingIngredient in recipe.RecipeIngredients.ToList())
        {
            _recipeIngredientRepository.Delete(existingIngredient);
        }

        await _recipeIngredientRepository.SaveChangesAsync(ct);

        foreach (var item in resolvedIngredients)
        {
            await _recipeIngredientRepository.AddAsync(new RecipeIngredient
            {
                RecipeId = recipe.Id,
                IngredientId = item.IngredientId,
                Quantity = item.Quantity,
                Unit = item.Unit,
                Notes = item.Notes
            }, ct);
        }

        _recipeRepository.Update(recipe);
        await _recipeRepository.SaveChangesAsync(ct);

        return await GetByIdAsync(recipe.Id, userId, isAdmin: false, ct);
    }

    public async Task<List<RecipeSummaryDto>> GetMyRecipesAsync(
        string userId,
        CancellationToken ct = default)
    {
        var recipes = await _recipeRepository
            .Query(asNoTracking: true)
            .Include(r => r.Category)
            .Include(r => r.CreatedByUser)
            .Include(r => r.Reviews)
            .Where(r => r.CreatedByUserId == userId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(ct);

        var favoriteIds = await GetUserFavoriteRecipeIdsAsync(userId, ct);
        return recipes.Select(r => MapSummary(r, favoriteIds.Contains(r.Id))).ToList();
    }

    public async Task<List<RecipeSummaryDto>> GetPendingRecipesAsync(CancellationToken ct = default)
    {
        var recipes = await _recipeRepository
            .Query(asNoTracking: true)
            .Include(r => r.Category)
            .Include(r => r.CreatedByUser)
            .Include(r => r.Reviews)
            .Where(r => !r.IsApproved && r.ApprovalStatus == RecipeApprovalStatus.Pending)
            .OrderBy(r => r.CreatedAtUtc)
            .ToListAsync(ct);

        return recipes.Select(r => MapSummary(r, false)).ToList();
    }

    public async Task<RecipeDetailDto> ApproveAsync(int id, CancellationToken ct = default)
    {
        var recipe = await _recipeRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Onaylanacak tarif bulunamadı.");

        recipe.IsApproved = true;
        recipe.ApprovalStatus = RecipeApprovalStatus.Approved;
        recipe.ReviewedAtUtc = DateTime.UtcNow;
        recipe.ReviewNote = "Yönetici tarafından onaylandı ve katalogda yayınlandı.";

        _recipeRepository.Update(recipe);
        await _recipeRepository.SaveChangesAsync(ct);

        return await GetByIdAsync(recipe.Id, null, isAdmin: true, ct);
    }

    public async Task<RecipeDetailDto> RejectAsync(int id, CancellationToken ct = default)
    {
        var recipe = await _recipeRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Reddedilecek tarif bulunamadı.");

        recipe.IsApproved = false;
        recipe.ApprovalStatus = RecipeApprovalStatus.Rejected;
        recipe.ReviewedAtUtc = DateTime.UtcNow;
        recipe.ReviewNote = "Yönetici tarafından reddedildi.";

        _recipeRepository.Update(recipe);
        await _recipeRepository.SaveChangesAsync(ct);

        return await GetByIdAsync(recipe.Id, null, isAdmin: true, ct);
    }

    public async Task<RecipeDetailDto> UpdateAsync(int id, CreateOrUpdateRecipeDto dto, CancellationToken ct = default)
    {
        await _recipeValidator.ValidateAndThrowAsync(dto, ct);

        var recipe = await _recipeRepository
            .Query(asNoTracking: false)
            .Include(r => r.RecipeIngredients)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Güncellenecek tarif bulunamadı.");

        await EnsureCategoryExistsAsync(dto.CategoryId, ct);
        var resolvedIngredients = await ResolveAndEnsureIngredientsAsync(dto.Ingredients, ct);

        recipe.Title = dto.Title.Trim();
        recipe.Slug = await GenerateUniqueSlugAsync(dto.Title, id, ct);
        recipe.Description = dto.Description.Trim();
        recipe.Instructions = dto.Instructions.Trim();
        recipe.PrepTimeMinutes = dto.PrepTimeMinutes;
        recipe.CookTimeMinutes = dto.CookTimeMinutes;
        recipe.Servings = dto.Servings;
        recipe.CaloriesPerServing = dto.CaloriesPerServing;
        recipe.ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl.Trim();
        recipe.CategoryId = dto.CategoryId;

        // Önce mevcut malzeme ilişkilerini veritabanından silerek (RecipeId, IngredientId) tekil indeks çakışmasını önle.
        foreach (var existingIngredient in recipe.RecipeIngredients.ToList())
        {
            _recipeIngredientRepository.Delete(existingIngredient);
        }

        await _recipeIngredientRepository.SaveChangesAsync(ct);

        foreach (var item in resolvedIngredients)
        {
            await _recipeIngredientRepository.AddAsync(new RecipeIngredient
            {
                RecipeId = recipe.Id,
                IngredientId = item.IngredientId,
                Quantity = item.Quantity,
                Unit = item.Unit,
                Notes = item.Notes
            }, ct);
        }

        _recipeRepository.Update(recipe);
        await _recipeRepository.SaveChangesAsync(ct);

        return await GetByIdAsync(recipe.Id, null, isAdmin: true, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var recipe = await _recipeRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException("Silinecek tarif bulunamadı.");

        _recipeRepository.Delete(recipe);
        await _recipeRepository.SaveChangesAsync(ct);
    }

    private async Task EnsureCategoryExistsAsync(int categoryId, CancellationToken ct)
    {
        var categoryExists = await _categoryRepository
            .Query(asNoTracking: true)
            .AnyAsync(c => c.Id == categoryId, ct);

        if (!categoryExists)
        {
            throw new NotFoundException("Belirtilen kategori bulunamadı.");
        }
    }

    private async Task<List<(int IngredientId, decimal Quantity, string Unit, string? Notes)>> ResolveAndEnsureIngredientsAsync(
        List<RecipeIngredientInputDto> inputs,
        CancellationToken ct)
    {
        var resolved = new List<(int IngredientId, decimal Quantity, string Unit, string? Notes)>();
        var seenIds = new HashSet<int>();

        foreach (var item in inputs)
        {
            int ingredientId;
            var unit = item.Unit.Trim();
            var notes = string.IsNullOrWhiteSpace(item.Notes) ? null : item.Notes.Trim();

            if (item.IngredientId.HasValue && item.IngredientId.Value > 0)
            {
                var exists = await _ingredientRepository
                    .Query(asNoTracking: true)
                    .AnyAsync(i => i.Id == item.IngredientId.Value, ct);

                if (!exists)
                {
                    throw new BadRequestException("Seçilen malzemelerden biri veya birkaçı sistemde bulunamadı.");
                }

                ingredientId = item.IngredientId.Value;
            }
            else
            {
                var cleanedName = NormalizeSpaces(item.IngredientName ?? string.Empty);
                var normalized = cleanedName.ToLower(TrCulture);

                var existingIngredient = await _ingredientRepository
                    .Query(asNoTracking: true)
                    .FirstOrDefaultAsync(i => i.NormalizedName == normalized || i.Name == cleanedName, ct);

                if (existingIngredient is not null)
                {
                    ingredientId = existingIngredient.Id;
                }
                else
                {
                    var displayName = FormatIngredientDisplayName(cleanedName);
                    var newIngredient = new Ingredient
                    {
                        Name = displayName,
                        NormalizedName = displayName.ToLower(TrCulture),
                        DefaultUnit = unit,
                        CaloriesPer100g = 0m
                    };

                    await _ingredientRepository.AddAsync(newIngredient, ct);
                    await _ingredientRepository.SaveChangesAsync(ct);
                    ingredientId = newIngredient.Id;
                }
            }

            if (!seenIds.Add(ingredientId))
            {
                throw new BadRequestException("Aynı malzeme bir tarifte birden fazla kez eklenemez.");
            }

            resolved.Add((ingredientId, item.Quantity, unit, notes));
        }

        return resolved;
    }

    private static string NormalizeSpaces(string value)
    {
        return string.Join(' ', value.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static string FormatIngredientDisplayName(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return value.Length == 1
            ? value.ToUpper(TrCulture)
            : string.Concat(value[..1].ToUpper(TrCulture), value[1..]);
    }

    private async Task<string> GenerateUniqueSlugAsync(string title, int? excludeRecipeId, CancellationToken ct)
    {
        var baseSlug = SlugHelper.GenerateSlug(title);
        if (string.IsNullOrWhiteSpace(baseSlug))
        {
            baseSlug = "tarif";
        }

        var candidate = baseSlug;
        var suffix = 2;

        while (await _recipeRepository
            .Query(asNoTracking: true)
            .AnyAsync(r => r.Slug == candidate && (!excludeRecipeId.HasValue || r.Id != excludeRecipeId.Value), ct))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }

    private async Task<HashSet<int>> GetUserFavoriteRecipeIdsAsync(string? userId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new HashSet<int>();
        }

        var ids = await _favoriteRepository
            .Query(asNoTracking: true)
            .Where(f => f.UserId == userId)
            .Select(f => f.RecipeId)
            .ToListAsync(ct);

        return ids.ToHashSet();
    }

    private static RecipeSummaryDto MapSummary(Recipe recipe, bool isFavorite)
    {
        var reviewCount = recipe.Reviews.Count;
        var averageRating = reviewCount == 0
            ? 0.0
            : Math.Round(recipe.Reviews.Average(r => r.Rating), 1, MidpointRounding.AwayFromZero);

        var statusLabel = recipe.ApprovalStatus switch
        {
            RecipeApprovalStatus.Pending => "Beklemede",
            RecipeApprovalStatus.Approved => "Onaylandı",
            RecipeApprovalStatus.Rejected => "Reddedildi",
            _ => "Beklemede"
        };

        return new RecipeSummaryDto
        {
            Id = recipe.Id,
            Title = recipe.Title,
            Slug = recipe.Slug,
            Description = recipe.Description,
            CategoryId = recipe.CategoryId,
            CategoryName = recipe.Category?.Name ?? string.Empty,
            PrepTimeMinutes = recipe.PrepTimeMinutes,
            CookTimeMinutes = recipe.CookTimeMinutes,
            Servings = recipe.Servings,
            CaloriesPerServing = recipe.CaloriesPerServing,
            ImageUrl = recipe.ImageUrl,
            AverageRating = averageRating,
            ReviewCount = reviewCount,
            IsFavorite = isFavorite,
            IsApproved = recipe.IsApproved,
            ApprovalStatus = recipe.ApprovalStatus.ToString(),
            ApprovalStatusLabel = statusLabel,
            CreatedByUserId = recipe.CreatedByUserId,
            CreatedByUserName = recipe.CreatedByUser?.FullName,
            CreatedAtUtc = recipe.CreatedAtUtc,
            ReviewedAtUtc = recipe.ReviewedAtUtc,
            ReviewNote = recipe.ReviewNote
        };
    }

    private static RecipeDetailDto MapDetail(Recipe recipe, bool isFavorite)
    {
        var summary = MapSummary(recipe, isFavorite);

        return new RecipeDetailDto
        {
            Id = summary.Id,
            Title = summary.Title,
            Slug = summary.Slug,
            Description = summary.Description,
            CategoryId = summary.CategoryId,
            CategoryName = summary.CategoryName,
            PrepTimeMinutes = summary.PrepTimeMinutes,
            CookTimeMinutes = summary.CookTimeMinutes,
            Servings = summary.Servings,
            CaloriesPerServing = summary.CaloriesPerServing,
            ImageUrl = summary.ImageUrl,
            AverageRating = summary.AverageRating,
            ReviewCount = summary.ReviewCount,
            IsFavorite = summary.IsFavorite,
            IsApproved = summary.IsApproved,
            ApprovalStatus = summary.ApprovalStatus,
            ApprovalStatusLabel = summary.ApprovalStatusLabel,
            CreatedByUserId = summary.CreatedByUserId,
            CreatedByUserName = summary.CreatedByUserName,
            CreatedAtUtc = summary.CreatedAtUtc,
            ReviewedAtUtc = summary.ReviewedAtUtc,
            ReviewNote = summary.ReviewNote,
            Instructions = recipe.Instructions,
            Ingredients = recipe.RecipeIngredients
                .OrderBy(ri => ri.Id)
                .Select(ri => new RecipeIngredientDto
                {
                    IngredientId = ri.IngredientId,
                    IngredientName = ri.Ingredient.Name,
                    Quantity = ri.Quantity,
                    Unit = ri.Unit,
                    Notes = ri.Notes
                })
                .ToList(),
            Reviews = recipe.Reviews
                .OrderByDescending(rr => rr.CreatedAtUtc)
                .Select(rr => new ReviewDto
                {
                    Id = rr.Id,
                    RecipeId = rr.RecipeId,
                    UserId = rr.UserId,
                    UserFullName = rr.User?.FullName ?? "Kullanıcı",
                    Rating = rr.Rating,
                    Comment = rr.Comment,
                    CreatedAtUtc = rr.CreatedAtUtc
                })
                .ToList()
        };
    }
}
