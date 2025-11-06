using System.Net;

namespace TodoListApp.WebApp.Services
{
    public sealed class AuthWebApiService : IAuthWebApiService
    {
        private readonly HttpClient http;

        public AuthWebApiService(HttpClient http) => this.http = http;

        public async Task<AuthResponseDto?> LoginAsync(string userNameOrEmail, string password, CancellationToken ct = default)
        {
            using var resp = await this.http.PostAsJsonAsync("api/auth/login", new { userNameOrEmail, password }, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync(ct);
                throw new HttpRequestException(string.IsNullOrWhiteSpace(err) ? resp.StatusCode.ToString() : err);
            }

            return await resp.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken: ct);
        }

        // 2-arg overload now forwards to the 3-arg with userName = email
        public Task<AuthResponseDto?> RegisterAsync(string email, string password, CancellationToken ct = default)
            => this.RegisterAsync(email, email, password, ct);

        public async Task<AuthResponseDto?> RegisterAsync(string email, string userName, string password, CancellationToken ct = default)
        {
            using var resp = await this.http.PostAsJsonAsync("api/auth/register", new { email, userName, password }, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var err = await resp.Content.ReadAsStringAsync(ct);
                throw new HttpRequestException(string.IsNullOrWhiteSpace(err) ? resp.StatusCode.ToString() : err);
            }

            return await resp.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken: ct);
        }

        // Tries /forgot-password, falls back to /forgot, and accepts either {status,token} or {ok,token}
        public async Task<(string Status, string? Token)> ForgotPasswordAsync(string email, string? redirectUrl = null, CancellationToken ct = default)
        {
            var body = new { email, redirectUrl };

            async Task<(string Status, string? Token)> ParseAsync(HttpResponseMessage r)
            {
                if (!r.IsSuccessStatusCode)
                {
                    return ("error", null);
                }

                var dict = await r.Content.ReadFromJsonAsync<Dictionary<string, object?>>(cancellationToken: ct)
                           ?? new Dictionary<string, object?>();

                string? token = dict.TryGetValue("token", out var tv) ? tv?.ToString() : null;

                if (dict.TryGetValue("status", out var sv) && sv is not null)
                {
                    return (sv.ToString()!, token);
                }

                if (dict.TryGetValue("ok", out var okv) && bool.TryParse(okv?.ToString(), out var okBool))
                {
                    return (okBool ? "Success" : "error", token);
                }

                return ("sent", token);
            }

            var resp1 = await this.http.PostAsJsonAsync("api/auth/forgot-password", body, ct);
            if (resp1.IsSuccessStatusCode || resp1.StatusCode != HttpStatusCode.NotFound)
            {
                return await ParseAsync(resp1);
            }

            var resp2 = await this.http.PostAsJsonAsync("api/auth/forgot", body, ct);
            return await ParseAsync(resp2);
        }

        // Tries /reset-password, falls back to /reset
        public async Task<bool> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default)
        {
            var body = new { email, token, newPassword };

            var resp1 = await this.http.PostAsJsonAsync("api/auth/reset-password", body, ct);
            if (resp1.IsSuccessStatusCode)
            {
                return true;
            }

            if (resp1.StatusCode != HttpStatusCode.NotFound)
            {
                return false;
            }

            var resp2 = await this.http.PostAsJsonAsync("api/auth/reset", body, ct);
            return resp2.IsSuccessStatusCode;
        }

        public async Task<MeDto?> MeAsync(CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync("api/auth/me", ct);
            if (!resp.IsSuccessStatusCode)
            {
                return null;
            }

            return await resp.Content.ReadFromJsonAsync<MeDto>(cancellationToken: ct);
        }
    }
}
