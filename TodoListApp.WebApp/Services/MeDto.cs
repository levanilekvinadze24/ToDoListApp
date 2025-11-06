namespace TodoListApp.WebApp.Services
{
    public sealed class MeDto
    {
        public string UserId { get; set; } = string.Empty;

        public string? UserName { get; set; }

        public string? Email { get; set; }
    }
}
