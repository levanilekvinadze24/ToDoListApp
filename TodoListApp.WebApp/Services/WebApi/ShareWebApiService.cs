using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using TodoListApp.WebApp.Models;

namespace TodoListApp.WebApp.Services.WebApi
{
    internal sealed class ShareWebApiService : IShareWebApiService
    {
        private readonly HttpClient http;

        // Ensure enums serialize as strings ("Viewer"/"Editor")
        private static readonly JsonSerializerOptions JsonOpts = new (JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter(), },
        };

        public ShareWebApiService(HttpClient http)
        {
            this.http = http ?? throw new ArgumentNullException(nameof(http));
        }

        public async Task<IReadOnlyList<ShareDto>> GetSharesAsync(int listId, CancellationToken ct)
        {
            using var resp = await this.http.GetAsync($"/api/todolists/{listId}/shares", ct);
            if (!resp.IsSuccessStatusCode)
            {
                var text = await resp.Content.ReadAsStringAsync(ct);
                throw new HttpRequestException($"GET shares failed ({(int)resp.StatusCode}): {text}");
            }

            var items = await resp.Content.ReadFromJsonAsync<List<ShareDto>>(JsonOpts, ct);
            return items ?? new List<ShareDto>();
        }

        // IMPORTANT: API expects UserEmail (camelCase in JSON → userEmail)
        public async Task<ShareDto> AddShareAsync(int listId, string userEmail, ShareRole role, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(userEmail))
            {
                throw new HttpRequestException("UserEmail is required.");
            }

            var url = $"/api/todolists/{listId}/shares";
            var body = new { userEmail, role }; // camelCase property name

            using var resp = await this.http.PostAsJsonAsync(url, body, JsonOpts, ct);

            if (!resp.IsSuccessStatusCode)
            {
                var text = await resp.Content.ReadAsStringAsync(ct);
                throw new HttpRequestException($"AddShare failed ({(int)resp.StatusCode}): {text}");
            }

            var dto = await resp.Content.ReadFromJsonAsync<ShareDto>(JsonOpts, ct);
            if (dto is null)
            {
                throw new HttpRequestException("AddShare failed: empty response.");
            }

            return dto;
        }

        public async Task<bool> UpdateShareRoleAsync(int listId, int shareId, ShareRole role, CancellationToken ct)
        {
            using var req = new HttpRequestMessage(HttpMethod.Patch, $"/api/todolists/{listId}/shares/{shareId}")
            {
                Content = JsonContent.Create(new { role }, options: JsonOpts),
            };

            using var resp = await this.http.SendAsync(req, ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                return false;
            }

            _ = resp.EnsureSuccessStatusCode();
            return true;
        }

        public async Task<bool> RemoveShareAsync(int listId, int shareId, CancellationToken ct)
        {
            using var resp = await this.http.DeleteAsync($"/api/todolists/{listId}/shares/{shareId}", ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                return false;
            }

            _ = resp.EnsureSuccessStatusCode();
            return true;
        }
    }
}
