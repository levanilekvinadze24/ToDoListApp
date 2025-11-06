namespace TodoListApp.WebApp.Services
{
    public interface IAuthWebApiService
    {
        Task<AuthResponseDto?> LoginAsync(string userNameOrEmail, string password, CancellationToken ct = default);

        Task<AuthResponseDto?> RegisterAsync(string email, string password, CancellationToken ct = default);

        Task<AuthResponseDto?> RegisterAsync(string email, string userName, string password, CancellationToken ct = default);

        // US29:
        Task<(string Status, string? Token)> ForgotPasswordAsync(string email, string? redirectUrl = null, CancellationToken ct = default);

        Task<bool> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default);

        Task<MeDto?> MeAsync(CancellationToken ct = default);
    }
}
