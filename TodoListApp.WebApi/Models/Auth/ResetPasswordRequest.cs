using System.ComponentModel.DataAnnotations;

namespace TodoListApp.WebApi.Models.Auth
{
    public sealed class ResetPasswordRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;

        [Required]
        public string NewPassword { get; set; } = string.Empty;
    }
}
