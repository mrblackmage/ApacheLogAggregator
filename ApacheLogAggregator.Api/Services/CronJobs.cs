using Hangfire;

namespace ApacheLogAggregator.Api.Services;
public class CronJobs
{
    private readonly IServiceProvider _sp;
    public CronJobs(IServiceProvider sp) => _sp = sp;

    [AutomaticRetry(Attempts = 3)]
    public async Task ParseLogsCron()
    {
        using var scope = _sp.CreateScope();
        var parser = scope.ServiceProvider.GetRequiredService<LogParserService>();
        await parser.ParseDirectoryAsync();
    }
}