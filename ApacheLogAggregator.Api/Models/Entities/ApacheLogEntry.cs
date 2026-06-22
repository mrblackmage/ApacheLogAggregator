namespace ApacheLogAggregator.Api.Models.Entities
{
    public class ApacheLogEntry
    {
        public long Id {  get; set; }
        public string Ip {  get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string Method { get; set; } = string.Empty;
        public string Url {  get; set; } = string.Empty;
        public int Status { get; set; }
        public long Size { get; set; }
        public string? Referer { get; set; }
        public string? UserAgent { get; set; }
        public string SourceFile { get; set; } = string.Empty;
        public DateTime ParsedAt { get; set; } = DateTime.UtcNow;
    }
}
