using ApacheLogAggregator.Api.Data;
using ApacheLogAggregator.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ApacheLogAggregator.Api.Services;
public class LogParserService
{
    private readonly AppDbContext _db;
    private readonly ApacheLogParser _parser;
    private readonly IConfiguration _cfg;
    private readonly ILogger<LogParserService> _log;

    public LogParserService(
        AppDbContext db,
        ApacheLogParser parser,
        IConfiguration cfg,
        ILogger<LogParserService> log)
    {
        _db = db;
        _parser = parser;
        _cfg = cfg;
        _log = log;
    }
    public async Task<ParseResult> ParseDirectoryAsync(CancellationToken ct = default)
    {
        var dir = _cfg["LogSettings:LogDirectory"] ?? "/var/log/apache2";
        var mask = _cfg["LogSettings:FileMask"] ?? "access*.log";

        if (!Directory.Exists(dir))
            throw new DirectoryNotFoundException($"Папка логов не найдена: {dir}");

        var files = Directory.GetFiles(dir, mask, SearchOption.TopDirectoryOnly);
        var result = new ParseResult { TotalFiles = files.Length };

        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var parsed = await ParseFileAsync(file, ct);
                result.TotalLines += parsed;
                result.ProcessedFiles++;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Ошибка парсинга файла {File}", file);
                result.Errors.Add($"{Path.GetFileName(file)}: {ex.Message}");
            }
        }
        return result;
    }
    public async Task<int> ParseFileAsync(string filePath, CancellationToken ct = default)
    {
        using var stream = File.OpenText(filePath);
        var entries = new List<ApacheLogEntry>();
        string? line;
        int lineNum = 0;

        while ((line = await stream.ReadLineAsync()) != null)
        {
            lineNum++;
            var entry = _parser.Parse(line, filePath);
            if (entry != null) entries.Add(entry);

            if (entries.Count >= 1000)
            {
                await _db.LogEntries.AddRangeAsync(entries, ct);
                await _db.SaveChangesAsync(ct);
                entries.Clear();
            }
        }

        if (entries.Count > 0)
        {
            await _db.LogEntries.AddRangeAsync(entries, ct);
            await _db.SaveChangesAsync(ct);
        }

        return lineNum;
    }
}
public class ParseResult
{
    public int TotalFiles { get; set; }
    public int ProcessedFiles { get; set; }
    public int TotalLines { get; set; }
    public List<string> Errors { get; set; } = new();
}