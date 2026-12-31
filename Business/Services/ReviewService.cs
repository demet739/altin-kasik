using Business.DTOs;
using Business.Exceptions;
using Business.Interfaces;
using DataAccess.Repositories;
using Entity.Entities;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Business.Services;

/// <summary>
/// Tarif puanlama ve yorum servisi.
/// </summary>
public class ReviewService : IReviewService
{
    private readonly IRepository<RecipeReview> _reviewRepository;
    private readonly IRepository<Recipe> _recipeRepository;
    private readonly IValidator<CreateReviewDto> _validator;

    public ReviewService(
        IRepository<RecipeReview> reviewRepository,
        IRepository<Recipe> recipeRepository,
        IValidator<CreateReviewDto> validator)
    {
        _reviewRepository = reviewRepository;
        _recipeRepository = recipeRepository;
        _validator = validator;
    }

    public async Task<List<ReviewDto>> GetByRecipeIdAsync(int recipeId, CancellationToken ct = default)
    {
        var recipeExists = await _recipeRepository
            .Query(asNoTracking: true)
            .AnyAsync(r => r.Id == recipeId && r.IsApproved && r.ApprovalStatus == RecipeApprovalStatus.Approved, ct);

        if (!recipeExists)
        {
            throw new NotFoundException("Tarif bulunamadı.");
        }

        return await _reviewRepository
            .Query(asNoTracking: true)
            .Where(r => r.RecipeId == recipeId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                RecipeId = r.RecipeId,
                UserId = r.UserId,
                UserFullName = r.User.FullName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAtUtc = r.CreatedAtUtc
            })
            .ToListAsync(ct);
    }

    public async Task<ReviewDto> AddReviewAsync(int recipeId, string userId, CreateReviewDto dto, CancellationToken ct = default)
    {
        await _validator.ValidateAndThrowAsync(dto, ct);

        var recipeExists = await _recipeRepository
            .Query(asNoTracking: true)
            .AnyAsync(r => r.Id == recipeId && r.IsApproved && r.ApprovalStatus == RecipeApprovalStatus.Approved, ct);

        if (!recipeExists)
        {
            throw new NotFoundException("Yorum eklenecek tarif bulunamadı.");
        }

        var review = new RecipeReview
        {
            RecipeId = recipeId,
            UserId = userId,
            Rating = dto.Rating,
            Comment = dto.Comment.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        await _reviewRepository.AddAsync(review, ct);
        await _reviewRepository.SaveChangesAsync(ct);

        return await _reviewRepository
            .Query(asNoTracking: true)
            .Where(r => r.Id == review.Id)
            .Select(r => new ReviewDto
            {
                Id = r.Id,
                RecipeId = r.RecipeId,
                UserId = r.UserId,
                UserFullName = r.User.FullName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAtUtc = r.CreatedAtUtc
            })
            .FirstAsync(ct);
    }

    public async Task DeleteReviewAsync(int recipeId, int reviewId, string userId, bool isAdmin, CancellationToken ct = default)
    {
        var review = await _reviewRepository
            .Query(asNoTracking: false)
            .FirstOrDefaultAsync(r => r.Id == reviewId && r.RecipeId == recipeId, ct)
            ?? throw new NotFoundException("Silinecek yorum bulunamadı.");

        if (review.UserId != userId && !isAdmin)
        {
            throw new ForbiddenException("Bu yorumu silme yetkiniz bulunmamaktadır.");
        }

        _reviewRepository.Delete(review);
        await _reviewRepository.SaveChangesAsync(ct);
    }
}
