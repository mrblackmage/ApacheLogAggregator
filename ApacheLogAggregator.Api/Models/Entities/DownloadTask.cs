namespace ApacheLogAggregator.Api.Models.Entities
{
    public class DownloadTask
    {
        public int Id { get; set; }
        public string Url { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public double Progress { get; set; }
        public long TotalSize { get; set; }
        public long DownloadedSize { get; set; }
        public string? FilePath { get; set; }
        public string? ErrorMessage { get; set; }
        public int UserID { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
