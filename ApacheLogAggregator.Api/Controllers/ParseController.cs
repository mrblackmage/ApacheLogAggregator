using ApacheLogAggregator.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApacheLogAggregator.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ParseController : ControllerBase
{
    private readonly LogParserService _parser;
    public ParseController(LogParserService parser)
    {
        _parser = parser;
    }

    [HttpPost("force")]
    public async Task<IActionResult> ForceParse()
    {
        var result = await _parser.ParseDirectoryAsync();
        return Ok(new
        {
            message = "Парсинг завершён",
            result.TotalFiles,
            result.ProcessedFiles,
            result.TotalLines,
            result.Errors
        });
    }
}