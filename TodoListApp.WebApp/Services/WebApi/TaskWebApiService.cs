using System.Net;
using System.Text.Json;
using TodoListApp.WebApp.Models;
using TasksModels = TodoListApp.WebApi.Models.TodoLists.Tasks; // PagedResult<TaskDto>, TaskDto

namespace TodoListApp.WebApp.Services.WebApi
{
    public sealed class TaskWebApiService : ITaskWebApiService
    {
        // ======================= Shared viewer message helpers =======================
        private const string ViewerDefaultMessage = "You’re a Viewer on this list and can’t modify it.";

        private readonly HttpClient http;

        public TaskWebApiService(HttpClient http)
        {
            this.http = http ?? throw new ArgumentNullException(nameof(http));
        }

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

            return ViewerDefaultMessage;
        }

        // ============================================================================
        public async Task<TasksModels.PagedResult<TasksModels.TaskDto>> GetByListPagedAsync(
            int listId,
            int page,
            int pageSize,
            CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync(
                new Uri($"api/todolists/{listId}/tasks?page={page}&pageSize={pageSize}", UriKind.Relative), ct);

            _ = resp.EnsureSuccessStatusCode();

            var payload = await resp.Content.ReadFromJsonAsync<
                TasksModels.PagedResult<TasksModels.TaskDto>
            >(cancellationToken: ct);

            return payload!;
        }

        public async Task<TasksModels.TaskDto?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync(new Uri($"api/tasks/{id}", UriKind.Relative), ct);

            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            _ = resp.EnsureSuccessStatusCode();

            // Read raw so we can normalize list id shape.
            var json = await resp.Content.ReadAsStringAsync(ct);

            // Try normal deserialize first (handles camelCase)
            var dto = JsonSerializer.Deserialize<TasksModels.TaskDto>(
                json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (dto is null)
            {
                return null;
            }

            // Some endpoints return "listId" instead of "todoListId".
            if (dto.TodoListId == 0)
            {
                using var doc = JsonDocument.Parse(json);

                // Prefer todoListId if present and non-zero
                if (doc.RootElement.TryGetProperty("todoListId", out var tl) &&
                    tl.TryGetInt32(out var tlv) && tlv != 0)
                {
                    dto = new TasksModels.TaskDto
                    {
                        Id = dto.Id,
                        TodoListId = tlv,
                        Title = dto.Title,
                        Description = dto.Description,
                        DueUtc = dto.DueUtc,
                        IsCompleted = dto.IsCompleted,
                        AssigneeUserId = dto.AssigneeUserId,
                    };
                }

                // Fallback to legacy "listId"
                else if (doc.RootElement.TryGetProperty("listId", out var li) &&
                         li.TryGetInt32(out var liv) && liv != 0)
                {
                    dto = new TasksModels.TaskDto
                    {
                        Id = dto.Id,
                        TodoListId = liv,
                        Title = dto.Title,
                        Description = dto.Description,
                        DueUtc = dto.DueUtc,
                        IsCompleted = dto.IsCompleted,
                        AssigneeUserId = dto.AssigneeUserId,
                    };
                }
            }

            return dto;
        }

        public async Task<TaskPagedResult> GetAssignedPagedAsync(
            string assigneeUserId,
            bool? isCompleted,
            DateTime? dueBefore,
            DateTime? dueAfter,
            string sortBy,
            bool desc,
            int page,
            int pageSize,
            CancellationToken ct = default)
        {
            var qs = new List<string>
            {
                $"assigneeUserId={Uri.EscapeDataString(assigneeUserId)}",
                $"sortBy={Uri.EscapeDataString(sortBy ?? "dueUtc")}",
                $"desc={(desc ? "true" : "false")}",
                $"page={page}",
                $"pageSize={pageSize}",
            };

            if (isCompleted is not null)
            {
                qs.Add($"isCompleted={(isCompleted.Value ? "true" : "false")}");
            }

            if (dueBefore is not null)
            {
                qs.Add($"dueBefore={Uri.EscapeDataString(dueBefore.Value.ToString("o"))}");
            }

            if (dueAfter is not null)
            {
                qs.Add($"dueAfter={Uri.EscapeDataString(dueAfter.Value.ToString("o"))}");
            }

            using var resp = await this.http.GetAsync(new Uri($"api/tasks?{string.Join("&", qs)}", UriKind.Relative), ct);
            _ = resp.EnsureSuccessStatusCode();

            var api = await resp.Content.ReadFromJsonAsync<
                TasksModels.PagedResult<TasksModels.TaskDto>
            >(cancellationToken: ct);

            var items = (api?.Items ?? Array.Empty<TasksModels.TaskDto>())
                .Select(d => new TaskWebApiModel(
                    id: d.Id,
                    todoListId: d.TodoListId,
                    title: d.Title,
                    description: d.Description,
                    dueUtc: d.DueUtc,
                    isCompleted: d.IsCompleted,
                    assigneeUserId: d.AssigneeUserId,
                    createdUtc: default))
                .ToArray();

            return new TaskPagedResult(
                items,
                api?.Total ?? 0,
                api?.Page ?? page,
                api?.PageSize ?? pageSize);
        }

        public async Task<bool> SetStatusAsync(int id, bool isCompleted, CancellationToken ct = default)
        {
            var body = JsonContent.Create(new { isCompleted, });

            using (var resp = await this.http.PatchAsync(new Uri($"api/tasks/{id}/status", UriKind.Relative), body, ct))
            {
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
                    throw new HttpRequestException(
                        $"PATCH /api/tasks/{id}/status failed: {(int)resp.StatusCode} {resp.ReasonPhrase}. Body: {detail}");
                }
            }

            using var verifyResp = await this.http.GetAsync(new Uri($"api/tasks/{id}", UriKind.Relative), ct);
            if (verifyResp.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            _ = verifyResp.EnsureSuccessStatusCode();

            var dto = await verifyResp.Content.ReadFromJsonAsync<TasksModels.TaskDto>(cancellationToken: ct);
            if (dto is null || dto.IsCompleted != isCompleted)
            {
                throw new HttpRequestException(
                    $"PATCH /api/tasks/{id}/status reported success but the task still shows IsCompleted={dto?.IsCompleted}.");
            }

            return true;
        }

        public async Task<bool> SetAssigneeAsync(int id, string? assigneeUserId, CancellationToken ct = default)
        {
            var body = JsonContent.Create(new { assigneeUserId, });
            using var resp = await this.http.PatchAsync(new Uri($"api/tasks/{id}/assignee", UriKind.Relative), body, ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            _ = resp.EnsureSuccessStatusCode();
            return true;
        }

        public async Task<TasksModels.TaskDto> CreateAsync(
            int listId,
            string title,
            string? description,
            DateTime? dueUtc,
            string? assigneeUserId,
            CancellationToken ct = default)
        {
            using var body = JsonContent.Create(new { title, description, dueUtc, assigneeUserId, });
            using var resp = await this.http.PostAsync(new Uri($"api/todolists/{listId}/tasks", UriKind.Relative), body, ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            if (!resp.IsSuccessStatusCode)
            {
                var detail = await resp.Content.ReadAsStringAsync(ct);
                throw new HttpRequestException($"POST /api/todolists/{listId}/tasks failed: {(int)resp.StatusCode} {resp.ReasonPhrase}. Body: {detail}");
            }

            var dto = await resp.Content.ReadFromJsonAsync<TasksModels.TaskDto>(cancellationToken: ct);
            return dto!;
        }

        // >>> IMPORTANT: list-scoped PUT URL <<<
        public async Task<bool> UpdateAsync(
            int id,
            string title,
            string? description,
            DateTime? dueUtc,
            bool isCompleted,
            string? assigneeUserId,
            int todoListId,
            CancellationToken ct = default)
        {
            var body = JsonContent.Create(new
            {
                todoListId,
                title,
                description,
                dueUtc,
                isCompleted,
                assigneeUserId,
            });

            using var resp = await this.http.PutAsync(new Uri($"api/todolists/{todoListId}/tasks/{id}", UriKind.Relative), body, ct);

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
                throw new HttpRequestException($"PUT /api/todolists/{todoListId}/tasks/{id} failed: {(int)resp.StatusCode} {resp.ReasonPhrase}. Body: {detail}");
            }

            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
        {
            using var resp = await this.http.DeleteAsync(new Uri($"api/tasks/{id}", UriKind.Relative), ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            _ = resp.EnsureSuccessStatusCode();
            return true;
        }

        public async Task<TaskPagedResult> SearchTasksAsync(
            string? title,
            DateTime? createdAfter,
            DateTime? createdBefore,
            DateTime? dueAfter,
            DateTime? dueBefore,
            string? assigneeUserId,
            int page,
            int pageSize,
            CancellationToken ct = default)
        {
            try
            {
                var qs = new List<string>
                {
                    $"page={page}",
                    $"pageSize={pageSize}",
                };

                if (!string.IsNullOrEmpty(title))
                {
                    qs.Add($"title={Uri.EscapeDataString(title)}");
                }

                if (createdAfter.HasValue)
                {
                    qs.Add($"createdAfter={Uri.EscapeDataString(createdAfter.Value.ToString("o"))}");
                }

                if (createdBefore.HasValue)
                {
                    qs.Add($"createdBefore={Uri.EscapeDataString(createdBefore.Value.ToString("o"))}");
                }

                if (dueAfter.HasValue)
                {
                    qs.Add($"dueAfter={Uri.EscapeDataString(dueAfter.Value.ToString("o"))}");
                }

                if (dueBefore.HasValue)
                {
                    qs.Add($"dueBefore={Uri.EscapeDataString(dueBefore.Value.ToString("o"))}");
                }

                var url = $"api/tasks/search?{string.Join("&", qs)}";

                using var resp = await this.http.GetAsync(new Uri(url, UriKind.Relative), ct);

                if (resp.StatusCode == HttpStatusCode.NotFound)
                {
                    return await this.SearchTasksFallbackAsync(
                        title, assigneeUserId, page, pageSize, ct);
                }

                _ = resp.EnsureSuccessStatusCode();

                var api = await resp.Content.ReadFromJsonAsync<
                    TasksModels.PagedResult<TasksModels.TaskDto>
                >(cancellationToken: ct);

                var items = (api?.Items ?? Array.Empty<TasksModels.TaskDto>())
                    .Select(d => new TaskWebApiModel(
                        id: d.Id,
                        todoListId: d.TodoListId,
                        title: d.Title,
                        description: d.Description,
                        dueUtc: d.DueUtc,
                        isCompleted: d.IsCompleted,
                        assigneeUserId: d.AssigneeUserId,
                        createdUtc: DateTime.UtcNow))
                    .ToArray();

                return new TaskPagedResult(
                    items,
                    api?.Total ?? 0,
                    api?.Page ?? page,
                    api?.PageSize ?? pageSize);
            }
            catch (HttpRequestException)
            {
                return new TaskPagedResult(
                    Array.Empty<TaskWebApiModel>(),
                    0,
                    page,
                    pageSize);
            }
            catch (OperationCanceledException)
            {
                return new TaskPagedResult(
                    Array.Empty<TaskWebApiModel>(),
                    0,
                    page,
                    pageSize);
            }
            catch (InvalidOperationException)
            {
                return new TaskPagedResult(
                    Array.Empty<TaskWebApiModel>(),
                    0,
                    page,
                    pageSize);
            }
        }

        private async Task<TaskPagedResult> SearchTasksFallbackAsync(
            string? title,
            string? assigneeUserId,
            int page,
            int pageSize,
            CancellationToken ct = default)
        {
            try
            {
                var result = await this.GetAssignedPagedAsync(
                    assigneeUserId: assigneeUserId ?? "current-user",
                    isCompleted: null,
                    dueBefore: null,
                    dueAfter: null,
                    sortBy: "title",
                    desc: false,
                    page: 1,
                    pageSize: 1000,
                    ct: ct);

                var filteredItems = result.items.AsEnumerable();

                if (!string.IsNullOrEmpty(title))
                {
                    filteredItems = filteredItems.Where(t =>
                        t.title.Contains(title, StringComparison.OrdinalIgnoreCase));
                }

                var totalCount = filteredItems.Count();
                var pagedItems = filteredItems
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return new TaskPagedResult(
                    pagedItems,
                    totalCount,
                    page,
                    pageSize);
            }
            catch (HttpRequestException)
            {
                return new TaskPagedResult(
                    Array.Empty<TaskWebApiModel>(),
                    0,
                    page,
                    pageSize);
            }
            catch (OperationCanceledException)
            {
                return new TaskPagedResult(
                    Array.Empty<TaskWebApiModel>(),
                    0,
                    page,
                    pageSize);
            }
            catch (InvalidOperationException)
            {
                return new TaskPagedResult(
                    Array.Empty<TaskWebApiModel>(),
                    0,
                    page,
                    pageSize);
            }
        }

        // ===================== EP5: Tags =====================
        public async Task<IEnumerable<TagWebApiModel>> GetTagsByTaskAsync(int taskId, CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync(new Uri($"api/tasks/{taskId}/tags", UriKind.Relative), ct);
            _ = resp.EnsureSuccessStatusCode();

            var payload = await resp.Content.ReadFromJsonAsync<IEnumerable<TagWebApiModel>>(cancellationToken: ct);
            return payload ?? Array.Empty<TagWebApiModel>();
        }

        public async Task AddTagAsync(int taskId, string tagName, CancellationToken ct = default)
        {
            var body = JsonContent.Create(new { tagName, });
            using var resp = await this.http.PostAsync(new Uri($"api/tasks/{taskId}/tags", UriKind.Relative), body, ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            _ = resp.EnsureSuccessStatusCode();
        }

        public async Task RemoveTagAsync(int taskId, int tagId, CancellationToken ct = default)
        {
            using var resp = await this.http.DeleteAsync(new Uri($"api/tasks/{taskId}/tags/{tagId}", UriKind.Relative), ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            _ = resp.EnsureSuccessStatusCode();
        }

        public async Task<IEnumerable<TagWebApiModel>> GetAllTagsAsync(CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync(new Uri("api/tags", UriKind.Relative), ct);
            _ = resp.EnsureSuccessStatusCode();

            var payload = await resp.Content.ReadFromJsonAsync<IEnumerable<TagWebApiModel>>(cancellationToken: ct);
            return payload ?? Array.Empty<TagWebApiModel>();
        }

        public async Task<TaskPagedResult> GetTasksByTagPagedAsync(int tagId, int page, int pageSize, CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync(new Uri($"api/tags/{tagId}/tasks?page={page}&pageSize={pageSize}", UriKind.Relative), ct);
            _ = resp.EnsureSuccessStatusCode();

            var api = await resp.Content.ReadFromJsonAsync<
                TasksModels.PagedResult<TasksModels.TaskDto>
            >(cancellationToken: ct);

            var items = (api?.Items ?? Array.Empty<TasksModels.TaskDto>())
                .Select(d => new TaskWebApiModel(
                    id: d.Id,
                    todoListId: d.TodoListId,
                    title: d.Title,
                    description: d.Description,
                    dueUtc: d.DueUtc,
                    isCompleted: d.IsCompleted,
                    assigneeUserId: d.AssigneeUserId,
                    createdUtc: default))
                .ToArray();

            return new TaskPagedResult(
                items,
                api?.Total ?? 0,
                api?.Page ?? page,
                api?.PageSize ?? pageSize);
        }

        public async Task<IEnumerable<CommentWebApiModel>> GetCommentsByTaskAsync(int taskId, CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync(new Uri($"api/tasks/{taskId}/comments", UriKind.Relative), ct);
            _ = resp.EnsureSuccessStatusCode();
            var payload = await resp.Content.ReadFromJsonAsync<IEnumerable<CommentWebApiModel>>(cancellationToken: ct);
            return payload ?? Array.Empty<CommentWebApiModel>();
        }

        public async Task<int> AddCommentAsync(int taskId, string text, CancellationToken ct = default)
        {
            var body = JsonContent.Create(new { text, });
            using var resp = await this.http.PostAsync(new Uri($"api/tasks/{taskId}/comments", UriKind.Relative), body, ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            _ = resp.EnsureSuccessStatusCode();
            var dto = await resp.Content.ReadFromJsonAsync<CommentWebApiModel>(cancellationToken: ct);
            return dto?.Id ?? 0;
        }

        public async Task<bool> UpdateCommentAsync(int taskId, int commentId, string text, CancellationToken ct = default)
        {
            using var body = JsonContent.Create(new { text, });
            using var resp = await this.http.PutAsync(new Uri($"api/tasks/{taskId}/comments/{commentId}", UriKind.Relative), body, ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            _ = resp.EnsureSuccessStatusCode();

            return true;
        }

        public async Task<bool> DeleteCommentAsync(int taskId, int commentId, CancellationToken ct = default)
        {
            using var resp = await this.http.DeleteAsync(new Uri($"api/tasks/{taskId}/comments/{commentId}", UriKind.Relative), ct);

            if (resp.StatusCode == HttpStatusCode.Forbidden)
            {
                var msg = await TryReadServerMessageAsync(resp, ct);
                throw new HttpRequestException(msg);
            }

            if (resp.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }

            _ = resp.EnsureSuccessStatusCode();
            return true;
        }

        // NEW: CanEdit probe (Owner/Editor true; Viewer false)
        public async Task<bool> CanEditAsync(int taskId, int todoListId, CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync(
                new Uri($"api/todolists/{todoListId}/tasks/{taskId}/can-edit", UriKind.Relative), ct);

            if (!resp.IsSuccessStatusCode)
            {
                return false;
            }

            using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            return doc.RootElement.TryGetProperty("canEdit", out var b) && b.GetBoolean();
        }

        public async Task<bool> CanCreateInListAsync(int listId, CancellationToken ct = default)
        {
            using var resp = await this.http.GetAsync(
                new Uri($"api/todolists/{listId}/tasks/can-create", UriKind.Relative), ct);

            if (!resp.IsSuccessStatusCode)
            {
                return false; // treat any error as "no"
            }

            using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

            return doc.RootElement.TryGetProperty("canEdit", out var b) && b.GetBoolean();
        }
    }
}
