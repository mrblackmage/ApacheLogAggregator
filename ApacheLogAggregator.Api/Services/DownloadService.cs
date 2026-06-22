using ApacheLogAggregator.Api.Data;
using ApacheLogAggregator.Api.Hubs;
using ApacheLogAggregator.Api.Models.Entities;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ApacheLogAggregator.Api.Services;
public class DownloadService
{
    private readonly AppDbContext _db;
    private readonly IHubContext<ProgressHub> _hub;
    private readonly IConfiguration _cfg;
    private readonly IHttpClientFactory _httpFactory;

    public DownloadService(
        AppDbContext db,
        IHubContext<ProgressHub> hub,
        IConfiguration cfg,
        IHttpClientFactory httpFactory)
    {
        _db = db;
        _hub = hub;
        _cfg = cfg;
        _httpFactory = httpFactory;
    }

    public async Task<DownloadTask> StartDownloadAsync(string url, int userId)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            throw new ArgumentException("Некорректный URL");

        var task = new DownloadTask
        {
            Url = url,
            UserId = userId,
            Status = "Pending"
        };
        _db.DownloadTasks.Add(task);
        await _db.SaveChangesAsync();

        _ = Task.Run(() => DownloadAsync(task.Id, uri));
        return task;
    }
    private async Task DownloadAsync(int taskId, Uri uri)
    {
        var task = await _db.DownloadTasks.FindAsync(taskId);
        if (task == null) return;

        try
        {
            task.Status = "Downloading";
            await _db.SaveChangesAsync();

            var tempDir = _cfg["DownloadSettings:TempDirectory"] ?? "./downloads";
            Directory.CreateDirectory(tempDir);
            var filePath = Path.Combine(tempDir, $"{taskId}_{Path.GetFileName(uri.LocalPath)}");
            task.FilePath = filePath;

            using var client = _httpFactory.CreateClient();
            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();

            task.TotalSize = response.Content.Headers.ContentLength ?? 0;
            await _db.SaveChangesAsync();
            await using var contentStream = await response.Content.ReadAsStreamAsync();
            await using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write);

            var buffer = new byte[81920];
            long totalRead = 0;
            int read;

            while ((read = await contentStream.ReadAsync(buffer)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, read));
                totalRead += read;
                task.DownloadedSize = totalRead;
                task.Progress = task.TotalSize > 0
                    ? Math.Round((double)totalRead / task.TotalSize * 100, 2)
                    : 0;

                await _db.SaveChangesAsync();
                await _hub.Clients.All.SendAsync("DownloadProgress", new
                {
                    TaskId = taskId,
                    Progress = task.Progress,
                    DownloadedSize = totalRead,
                    TotalSize = task.TotalSize
                });
            }

            task.Status = "Completed";
            task.Progress = 100;
            await _db.SaveChangesAsync();
            await _hub.Clients.All.SendAsync("DownloadCompleted", new
            {
                TaskId = taskId,
                FilePath = filePath
            });
        }
        catch (Exception ex)
        {
            task.Status = "Failed";
            task.ErrorMessage = ex.Message;
            await _db.SaveChangesAsync();
            await _hub.Clients.All.SendAsync("DownloadFailed", new
            {
                TaskId = taskId,
                Error = ex.Message
            });
        }
    }
}