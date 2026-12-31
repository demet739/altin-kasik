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
/// Kategori iş mantığı servisi.
/// </summary>
public class CategoryService : ICategoryService
{
    private readonly IRepository<Category> _categoryRepository;
    private readonly IRepository<Recipe> _recipeRepository;
    private readonly IValidator<CreateOrUpdateCategoryDto> _validator;

    public CategoryService(
        IRepository<Category> categoryRepository,
        IRepository<Recipe> recipeRepository,
        IValidator<CreateOrUpdateCategoryDto> validator)
    {
        _categoryRepository = categoryRepository;
        _recipeRepository = recipeRepository;
        _validator = validator;
    }

    public async Task<List<CategoryDto>> GetAllAsync(CancellationToken ct = default)
    {
        return await _categoryRepository
            .Query(asNoTracking: true)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Description = c.Description,
                RecipeCount = c.Recipes.Count(r => r.IsApproved && r.ApprovalStatus == RecipeApprovalStatus.Approved)
            })
            .ToListAsync(ct);
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var category = await _categoryRepository
            .Query(asNoTracking: true)
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Slug = c.Slug,
                Description = c.Description,
                RecipeCount = c.Recipes.Count(r => r.IsApproved && r.ApprovalStatus == RecipeApprovalStatus.Approved)
            })
            .FirstOrDefaultAsync(ct);

        return category ?? throw new NotFoundException("Kategori bulunamadı.");
    }

    public async Task<CategoryDto> CreateAsync(CreateOrUpdateCategoryDto dto, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(dto, ct);

        var name = dto.Name.Trim();

        var exists = await _categoryRepository
            .Query(asNoTracking: true)
            .AnyAsync(c => c.Name == name, ct);

        if (exists)
        {
            throw new ConflictException("Bu isimde bir kategori zaten mevcut.");
        }

        var slug = await GenerateUniqueSlugAsync(name, null, ct);

        var category = new Category
        {
            Name = name,
            Slug = slug,
            Description = dto.Description?.Trim()
        };

        await _categoryRepository.AddAsync(category, ct);
        await _categoryRepository.SaveChangesAsync(ct);

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            Description = category.Description,
            RecipeCount = 0
        };
    }

    public async Task<CategoryDto> UpdateAsync(int id, CreateOrUpdateCategoryDto dto, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(dto, ct);

        var category = await _categoryRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("Güncellenecek kategori bulunamadı.");

        var name = dto.Name.Trim();

        var duplicate = await _categoryRepository
            .Query(asNoTracking: true)
            .AnyAsync(c => c.Id != id && c.Name == name, ct);

        if (duplicate)
        {
            throw new ConflictException("Bu isimde başka bir kategori zaten mevcut.");
        }

        category.Name = name;
        category.Slug = await GenerateUniqueSlugAsync(name, id, ct);
        category.Description = dto.Description?.Trim();

        _categoryRepository.Update(category);
        await _categoryRepository.SaveChangesAsync(ct);

        var recipeCount = await _recipeRepository
            .Query(asNoTracking: true)
            .CountAsync(r => r.CategoryId == id && r.IsApproved && r.ApprovalStatus == RecipeApprovalStatus.Approved, ct);

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            Description = category.Description,
            RecipeCount = recipeCount
        };
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var category = await _categoryRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("Silinecek kategori bulunamadı.");

        var hasRecipes = await _recipeRepository
            .Query(asNoTracking: true)
            .AnyAsync(r => r.CategoryId == id, ct);

        if (hasRecipes)
        {
            throw new ConflictException("Bu kategoriye bağlı tarifler olduğu için silinemez.");
        }

        _categoryRepository.Delete(category);
        await _categoryRepository.SaveChangesAsync(ct);
    }

    private async Task<string> GenerateUniqueSlugAsync(string name, int? excludeCategoryId, CancellationToken ct)
    {
        var baseSlug = SlugHelper.GenerateSlug(name);
        if (string.IsNullOrWhiteSpace(baseSlug))
        {
            baseSlug = "kategori";
        }

        var candidate = baseSlug;
        var suffix = 2;

        while (await _categoryRepository
            .Query(asNoTracking: true)
            .AnyAsync(c => c.Slug == candidate && (!excludeCategoryId.HasValue || c.Id != excludeCategoryId.Value), ct))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }
}
