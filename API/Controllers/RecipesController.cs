using System.Security.Claims;
using Business.DTOs;
using Business.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class RecipesController : ControllerBase
{
    private readonly IRecipeService _recipeService;

    public RecipesController(IRecipeService recipeService)
    {
        _recipeService = recipeService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResultDto<RecipeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResultDto<RecipeSummaryDto>>> GetPaged(
        [FromQuery] int? categoryId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken ct = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _recipeService.GetPagedAsync(categoryId, search, page, pageSize, userId, ct);
        return Ok(result);
    }

    [HttpGet("mine")]
    [Authorize]
    [ProducesResponseType(typeof(List<RecipeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RecipeSummaryDto>>> GetMine(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var recipes = await _recipeService.GetMyRecipesAsync(userId, ct);
        return Ok(recipes);
    }

    [HttpGet("pending")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(List<RecipeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RecipeSummaryDto>>> GetPending(CancellationToken ct)
    {
        var recipes = await _recipeService.GetPendingRecipesAsync(ct);
        return Ok(recipes);
    }

    [HttpPost("submit")]
    [Authorize]
    [ProducesResponseType(typeof(RecipeDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RecipeDetailDto>> Submit([FromBody] CreateOrUpdateRecipeDto dto, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var submitted = await _recipeService.SubmitByUserAsync(userId, dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = submitted.Id }, submitted);
    }

    [HttpPut("{id:int}/mine")]
    [Authorize]
    [ProducesResponseType(typeof(RecipeDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeDetailDto>> UpdateMine(int id, [FromBody] CreateOrUpdateRecipeDto dto, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var updated = await _recipeService.UpdateByUserAsync(id, userId, dto, ct);
        return Ok(updated);
    }

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(RecipeDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeDetailDto>> Approve(int id, CancellationToken ct)
    {
        var approved = await _recipeService.ApproveAsync(id, ct);
        return Ok(approved);
    }

    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(RecipeDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeDetailDto>> Reject(int id, CancellationToken ct)
    {
        var rejected = await _recipeService.RejectAsync(id, ct);
        return Ok(rejected);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RecipeDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeDetailDto>> GetById(int id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = User.IsInRole("Admin");
        var recipe = await _recipeService.GetByIdAsync(id, userId, isAdmin, ct);
        return Ok(recipe);
    }

    [HttpPost("match")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(List<RecipeMatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<RecipeMatchDto>>> MatchRecipes([FromBody] RecipeMatchRequestDto dto, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var matches = await _recipeService.MatchRecipesAsync(dto, userId, ct);
        return Ok(matches);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(RecipeDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RecipeDetailDto>> Create([FromBody] CreateOrUpdateRecipeDto dto, CancellationToken ct)
    {
        var adminUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var created = await _recipeService.CreateAsync(dto, adminUserId, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(RecipeDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeDetailDto>> Update(int id, [FromBody] CreateOrUpdateRecipeDto dto, CancellationToken ct)
    {
        var updated = await _recipeService.UpdateAsync(id, dto, ct);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _recipeService.DeleteAsync(id, ct);
        return NoContent();
    }
}
