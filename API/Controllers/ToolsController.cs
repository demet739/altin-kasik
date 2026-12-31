using Business.DTOs;
using Business.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ToolsController : ControllerBase
{
    private readonly IKitchenConverterService _converterService;

    public ToolsController(IKitchenConverterService converterService)
    {
        _converterService = converterService;
    }

    [HttpGet("convert")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(UnitConversionResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    public ActionResult<UnitConversionResultDto> Convert(
        [FromQuery] decimal value,
        [FromQuery] string fromUnit,
        [FromQuery] string toUnit,
        [FromQuery] string? ingredientType = "su")
    {
        var result = _converterService.Convert(value, fromUnit, toUnit, ingredientType);
        return Ok(result);
    }
}
