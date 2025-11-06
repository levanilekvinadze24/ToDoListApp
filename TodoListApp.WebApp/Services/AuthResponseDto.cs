namespace TodoListApp.WebApp.Services
{
    public sealed class AuthResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;

        public DateTime ExpiresUtc { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string? UserName { get; set; }

        public string? Email { get; set; }
    }
}
