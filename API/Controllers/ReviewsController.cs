using System.Security.Claims;
using Business.DTOs;
using Business.Exceptions;
using Business.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/recipes/{recipeId:int}/[controller]")]
[Produces("application/json")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<ReviewDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ReviewDto>>> GetByRecipe(int recipeId, CancellationToken ct)
    {
        var reviews = await _reviewService.GetByRecipeIdAsync(recipeId, ct);
        return Ok(reviews);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(ReviewDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDto>> Add(int recipeId, [FromBody] CreateReviewDto dto, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var review = await _reviewService.AddReviewAsync(recipeId, userId, dto, ct);
        return StatusCode(StatusCodes.Status201Created, review);
    }

    [HttpDelete("{reviewId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int recipeId, int reviewId, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        await _reviewService.DeleteReviewAsync(recipeId, reviewId, userId, isAdmin, ct);
        return NoContent();
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedException("Kullanıcı kimliği doğrulanamadı.");
    }
}
