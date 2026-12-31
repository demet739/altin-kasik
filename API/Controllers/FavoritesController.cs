using System.Security.Claims;
using Business.DTOs;
using Business.Exceptions;
using Business.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class FavoritesController : ControllerBase
{
    private readonly IFavoriteService _favoriteService;

    public FavoritesController(IFavoriteService favoriteService)
    {
        _favoriteService = favoriteService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<RecipeSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RecipeSummaryDto>>> GetAll(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var favorites = await _favoriteService.GetUserFavoritesAsync(userId, ct);
        return Ok(favorites);
    }

    [HttpPost("{recipeId:int}")]
    [ProducesResponseType(typeof(FavoriteStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FavoriteStatusDto>> Add(int recipeId, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var status = await _favoriteService.AddFavoriteAsync(userId, recipeId, ct);
        return Ok(status);
    }

    [HttpDelete("{recipeId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remove(int recipeId, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        await _favoriteService.RemoveFavoriteAsync(userId, recipeId, ct);
        return NoContent();
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedException("Kullanıcı kimliği doğrulanamadı.");
    }
}
