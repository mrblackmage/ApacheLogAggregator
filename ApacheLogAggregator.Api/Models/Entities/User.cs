namespace ApacheLogAggregator.Api.Models.Entities
{
    public class User
    {
        public int id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswwordHash { get; set; } = string.Empty;
        public string Role { get; set; } = "User";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
