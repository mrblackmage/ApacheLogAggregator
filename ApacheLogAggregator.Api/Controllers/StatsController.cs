using ApacheLogAggregator.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApacheLogAggregator.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StatsController : ControllerBase
{
    private readonly AppDbContext _db;
    public StatsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("by-ip")]
    public async Task<IActionResult> GroupByIp(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        var q = _db.LogEntries.AsQueryable();
        if (from.HasValue) q = q.Where(e => e.Timestamp >= from.Value);
        if (to.HasValue) q = q.Where(e => e.Timestamp <= to.Value);

        var result = await q
            .GroupBy(e => e.Ip)
            .Select(g => new
            {
                Ip = g.Key,
                Count = g.Count(),
                TotalBytes = g.Sum(e => e.Size),
                LastSeen = g.Max(e => e.Timestamp)
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        return Ok(result);
    }

    [HttpGet("by-date")]
    public async Task<IActionResult> GroupByDate(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        var q = _db.LogEntries.AsQueryable();
        if (from.HasValue) q = q.Where(e => e.Timestamp >= from.Value);
        if (to.HasValue) q = q.Where(e => e.Timestamp <= to.Value);

        var result = await q
            .GroupBy(e => e.Timestamp.Date)
            .Select(g => new
            {
                Date = g.Key,
                Count = g.Count(),
                TotalBytes = g.Sum(e => e.Size)
            })
            .OrderBy(x => x.Date)
            .ToListAsync();

        return Ok(result);
    }
}