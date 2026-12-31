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
public class NotebookController : ControllerBase
{
    private readonly INotebookService _notebookService;

    public NotebookController(INotebookService notebookService)
    {
        _notebookService = notebookService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ShoppingNotebookItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ShoppingNotebookItemDto>>> GetAll(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var items = await _notebookService.GetUserItemsAsync(userId, ct);
        return Ok(items);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ShoppingNotebookItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ShoppingNotebookItemDto>> Add([FromBody] CreateNotebookItemDto dto, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var created = await _notebookService.AddItemAsync(userId, dto, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPost("missing-from-recipe")]
    [ProducesResponseType(typeof(List<ShoppingNotebookItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ShoppingNotebookItemDto>>> AddMissingFromRecipe(
        [FromBody] AddMissingFromRecipeDto dto,
        CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var added = await _notebookService.AddMissingFromRecipeAsync(userId, dto, ct);
        return Ok(added);
    }

    [HttpPatch("{id:int}/toggle")]
    [ProducesResponseType(typeof(ShoppingNotebookItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShoppingNotebookItemDto>> Toggle(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var updated = await _notebookService.TogglePurchasedAsync(userId, id, ct);
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        await _notebookService.DeleteItemAsync(userId, id, ct);
        return NoContent();
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedException("Kullanıcı kimliği doğrulanamadı.");
    }
}
