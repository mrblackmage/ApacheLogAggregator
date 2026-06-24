using ApacheLogAggregator.Api.Data;
using ApacheLogAggregator.Api.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApacheLogAggregator.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LogsController : ControllerBase
{
    private readonly AppDbContext _db;

    public LogsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetLogs(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? ip,
        [FromQuery] string? keyword,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _db.LogEntries.AsQueryable();

        if (from.HasValue) query = query.Where(e => e.Timestamp >= from.Value);
        if (to.HasValue) query = query.Where(e => e.Timestamp <= to.Value);
        if (!string.IsNullOrWhiteSpace(ip))
            query = query.Where(e => e.Ip.Contains(ip));
        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(e =>
                e.Url.Contains(keyword) ||
                (e.UserAgent != null && e.UserAgent.Contains(keyword)));

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(e => e.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }

    
    [HttpGet("urls")]
    public async Task<IActionResult> GetUniqueUrls([FromQuery] string? keyword)
    {
        var query = _db.LogEntries
            .Select(e => e.Url)
            .Distinct();

        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(u => u != null && u.Contains(keyword));

        var urls = await query
            .OrderBy(u => u)
            .Take(500)
            .ToListAsync();

        return Ok(urls);
    }
}