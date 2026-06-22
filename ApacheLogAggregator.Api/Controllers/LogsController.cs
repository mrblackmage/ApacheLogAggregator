using Microsoft.AspNetCore.Http.HttpResults;
using ApacheLogAggregator.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApacheLogAggregator.Api.Controllers
{
    [ApiController, Route("api/[controller]")]
    [Authorize]
    public class LogsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public LogsController(AppDbContext db) => _db = db;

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
            if (from.HasValue)
                query = query.Where(e => e.Timestamp >= from.Value);
            if (to.HasValue)
                query = query.Where(e => e.Timestamp <= to.Value);
            if (!string.IsNullOrWhiteSpace(ip))
                query = query.Where(e => e.Ip.Contains(ip));

            var urls = await query.Take(500).ToListAsync();
            return Ok(urls);

        }
    }
}
