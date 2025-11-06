using System.Net;
using System.Text.Json;
using TodoListApp.WebApp.Models;

namespace TodoListApp.WebApp.Services
{
    internal sealed class TodoListWebApiService : ITodoListWebApiService
    {
        private readonly HttpClient http;

        public TodoListWebApiService(HttpClient http) => this.http = http;

        // Reads API-provided message on 403; falls back to viewer text if missing.
        private static async Task<string> TryReadServerMessageAsync(HttpResponseMessage resp, CancellationToken ct)
        {
            try
            {
                var json = await resp.Content.ReadAsStringAsync(ct);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    using var doc = JsonDocument.Parse(json);
                    if (doc.RootElement.TryGetProperty("message", out var m))
                    {
                        var msg = m.GetString();
                        if (!string.IsNullOrWhiteSpace(msg))
                        {
                            return msg!;
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (JsonException)
            {
            }
            catch (NotSupportedException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }

            // Fallback only if API didn't send a message
            return "You’re a Viewer on this list and can’t modify it.";
        }

        public async Task<PagedResult<TodoListWebApiModel>> GetPagedAsync(int page, int pageSize, CancellationToken ct)
        {
            var url = $"/api/todolists?page={page}&pageSize={pageSize}";
            var result = await this.http.GetFromJsonAsync<PagedResult<TodoListWebApiModel>>(url, ct);
            return result ?? new PagedResult<TodoListWebApiModel>(Array.Empty<TodoListWebApiModel>(), 0, page, pageSize);
        }

        public Task<TodoListWebApiModel?> GetByIdAsync(int id, CancellationToken ct)
            => this.http.GetFromJsonAsync<TodoListWebApiModel>($"/api/todolists/{id}", ct);

        public async Task<TodoListWebApiModel> CreateAsync(string title, string? description, CancellationToken ct)
        {
            var req = new CreateTodoListRequest(title, description);
            using var resp = await this.http.PostAsJsonAsync("/api/todolists", req, ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            _ = resp.EnsureSuccessStatusCode();
            var created = await resp.Content.ReadFromJsonAsync<TodoListWebApiModel>(cancellationToken: ct);
            return created!;
        }

        public async Task<bool> UpdateAsync(int id, string title, string? description, CancellationToken ct)
        {
            var req = new UpdateTodoListRequest(title, description);
            using var resp = await this.http.PutAsJsonAsync($"/api/todolists/{id}", req, ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            if (!resp.IsSuccessStatusCode)
            {
                var detail = await resp.Content.ReadAsStringAsync(ct);
                throw new HttpRequestException($"PUT /api/todolists/{id} failed: {(int)resp.StatusCode} {resp.ReasonPhrase}. Body: {detail}");
            }

            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken ct)
        {
            using var resp = await this.http.DeleteAsync($"/api/todolists/{id}", ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                // Try to read { message } from API; if missing, use a delete-specific default
                var msg = await TryReadServerMessageAsync(resp, ct);
                if (string.IsNullOrWhiteSpace(msg))
                {
                    msg = "Only the list owner can delete this list.";
                }

                throw new HttpRequestException(msg);
            }

            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            _ = resp.EnsureSuccessStatusCode();
            return true;
        }

        public async Task<PagedResult<TodoListWebApiModel>> GetAccessiblePagedAsync(int page, int pageSize, CancellationToken ct)
        {
            var url = $"/api/todolists/accessible?page={page}&pageSize={pageSize}";
            var result = await this.http.GetFromJsonAsync<PagedResult<TodoListWebApiModel>>(url, ct);
            return result ?? await this.GetPagedAsync(page, pageSize, ct);
        }

        public async Task<bool> CanManageSharesAsync(int listId, CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync($"/api/todolists/{listId}/can-manage-shares", ct);

            if (!resp.IsSuccessStatusCode)
            {
                // If the probe fails for any reason, be safe and hide the UI.
                return false;
            }

            using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            return doc.RootElement.TryGetProperty("canManageShares", out var v) && v.GetBoolean();
        }
    }
}
