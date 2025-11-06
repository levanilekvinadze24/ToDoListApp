using System.ComponentModel.DataAnnotations;

namespace TodoListApp.WebApp.Models
{
    public sealed class RegisterVm
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        // optional (API will default to Email if omitted)
        public string? UserName { get; set; }

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), Compare(nameof(Password))]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public sealed class ForgotPasswordVm
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
