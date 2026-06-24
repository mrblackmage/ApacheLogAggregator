namespace ApacheLogAggregator.Api.Models.DTOs
{
    public class AuthResponse
    {
        /// JWT-токен для авторизации последующих запросов
        public string Token { get; set; } = string.Empty;

        /// Имя пользователя
        public string Username { get; set; } = string.Empty;

        /// Роль пользователя (User/Admin)
        public string Role { get; set; } = string.Empty;
    }
}
