namespace TodoListApp.WebApp.Models;

public sealed class AuthResultDto
{
    // სახელები ზუსტად ემთხვევა API JSON-ს
    public string AccessToken { get; set; } = null!;

    public DateTime ExpiresUtc { get; set; }

    public string UserId { get; set; } = null!;

    public string? UserName { get; set; }

    public string? Email { get; set; }
}
