using System.ComponentModel.DataAnnotations;

namespace TodoListApp.WebApi.Models.Auth
{
    public sealed class ForgotPasswordRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        // optional: where your UI handles reset; API can send email containing this link
        public string? RedirectUrl { get; set; }
    }
}
