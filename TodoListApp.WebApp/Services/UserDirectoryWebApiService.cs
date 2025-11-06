using System.Net.Http.Json;

namespace TodoListApp.WebApp.Services
{
    public interface IUserDirectoryWebApiService
    {
        Task<Dictionary<string, string>> GetEmailsByIdsAsync(IEnumerable<string?> ids, CancellationToken ct = default);
    }

    internal sealed class UserDirectoryWebApiService : IUserDirectoryWebApiService
    {
        private readonly HttpClient http;

        public UserDirectoryWebApiService(HttpClient http)
        {
            this.http = http ?? throw new ArgumentNullException(nameof(http));
        }

        public async Task<Dictionary<string, string>> GetEmailsByIdsAsync(IEnumerable<string?> ids, CancellationToken ct = default)
        {
            var list = ids?.Where(s => !string.IsNullOrWhiteSpace(s)) !
                           .Distinct(StringComparer.Ordinal)
                           .ToArray() ?? Array.Empty<string>();

            if (list.Length == 0)
            {
                return new Dictionary<string, string>();
            }

            var url = $"/api/users/emails?ids={Uri.EscapeDataString(string.Join(',', list))}";
            var map = await this.http.GetFromJsonAsync<Dictionary<string, string>>(url, ct).ConfigureAwait(false);
            return map ?? new Dictionary<string, string>();
        }
    }
}
