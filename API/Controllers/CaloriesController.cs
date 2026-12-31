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
public class CaloriesController : ControllerBase
{
    private readonly ICalorieService _calorieService;

    public CaloriesController(ICalorieService calorieService)
    {
        _calorieService = calorieService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(DailyCalorieSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DailyCalorieSummaryDto>> GetDailySummary([FromQuery] DateOnly? date, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var summary = await _calorieService.GetDailySummaryAsync(userId, date, ct);
        return Ok(summary);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CalorieLogEntryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CalorieLogEntryDto>> AddEntry([FromBody] CreateCalorieLogDto dto, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        var entry = await _calorieService.AddEntryAsync(userId, dto, ct);
        return StatusCode(StatusCodes.Status201Created, entry);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteEntry(int id, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        await _calorieService.DeleteEntryAsync(userId, id, ct);
        return NoContent();
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedException("Kullanıcı kimliği doğrulanamadı.");
    }
}
