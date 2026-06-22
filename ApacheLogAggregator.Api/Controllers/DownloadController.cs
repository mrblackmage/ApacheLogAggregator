using ApacheLogAggregator.Api.Data;
using ApacheLogAggregator.Api.Models.DTOs;
using ApacheLogAggregator.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ApacheLogAggregator.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DownloadController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly DownloadService _download;
    public DownloadController(AppDbContext db, DownloadService download)
    {
        _db = db;
        _download = download;
    }

    [HttpPost("start")]
    public async Task<IActionResult> Start([FromBody] DownloadUrlDto dto)
    {
        var userIdClaim = User.FindFirst("id")?.Value;
        if (string.IsNullOrEmpty(userIdClaim))
            return Unauthorized(new { error = "Не удалось определить пользователя" });

        var userId = int.Parse(userIdClaim);
        var task = await _download.StartDownloadAsync(dto.Url, userId);
        return Ok(new { taskId = task.Id, status = task.Status });
    }

    [HttpGet]
    public async Task<IActionResult> List()
    {
        var userIdClaim = User.FindFirst("id")?.Value;
        if (string.IsNullOrEmpty(userIdClaim))
            return Unauthorized();

        var userId = int.Parse(userIdClaim);
        var tasks = await _db.DownloadTasks
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
        return Ok(tasks);
    }

    [HttpGet("{id}/content")]
    public async Task<IActionResult> Content(int id)
    {
        var task = await _db.DownloadTasks.FindAsync(id);
        if (task == null || task.FilePath == null || !System.IO.File.Exists(task.FilePath))
            return NotFound(new { error = "Файл не найден" });

        var content = await System.IO.File.ReadAllTextAsync(task.FilePath);
        return Ok(new { task.Id, task.Url, task.Status, content });
    }
}