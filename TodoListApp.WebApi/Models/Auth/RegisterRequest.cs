using System.ComponentModel.DataAnnotations;

namespace TodoListApp.WebApi.Models.Auth;

public sealed class RegisterRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = null!;

    [Required]
    public string UserName { get; set; } = null!;

    [Required, MinLength(6)]
    public string Password { get; set; } = null!;
}
