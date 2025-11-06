// PATH: TodoListApp.WebApp/Controllers/AssignedController.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Models;
using WebApiServices = TodoListApp.WebApp.Services.WebApi;

namespace TodoListApp.WebApp.Controllers
{
    [Authorize]
    public sealed class AssignedController : Controller
    {
        private readonly WebApiServices.ITaskWebApiService tasks;
        private readonly IConfiguration cfg;

        public AssignedController(
            WebApiServices.ITaskWebApiService tasks,
            IConfiguration cfg)
        {
            this.tasks = tasks;
            this.cfg = cfg;
        }

        // GET /Assigned
        public async Task<IActionResult> Index(
            string? assigneeUserId,
            bool? isCompleted,
            DateTime? dueBefore,
            DateTime? dueAfter,
            string sortBy = "dueUtc",
            bool desc = false,
            int page = 1,
            int pageSize = 20,
            bool onlyOverdue = false,
            bool fromFilter = false,
            long? cb = null,                  // cache buster (ignored by action)
            CancellationToken ct = default)
        {
            // consume cb to satisfy IDE0060 (we only need it to vary the query string)
            _ = cb;

            assigneeUserId = this.NormalizeAssignee(assigneeUserId);

            if (page < 1)
            {
                page = 1;
            }

            if (pageSize < 1)
            {
                pageSize = 20;
            }

            if (pageSize > 100)
            {
                pageSize = 100;
            }

            // US12 default: first open (not from filter) => show Active
            if (!fromFilter && isCompleted is null)
            {
                isCompleted = false;
            }

            // Only overdue ⇒ force Active and set dueBefore=now (UTC)
            if (onlyOverdue)
            {
                isCompleted = false;
                if (dueBefore is null)
                {
                    dueBefore = DateTime.UtcNow;
                }
            }

            TaskPagedResult result;

            try
            {
                result = await this.tasks.GetAssignedPagedAsync(
                    assigneeUserId,
                    isCompleted,
                    dueBefore,
                    dueAfter,
                    sortBy,
                    desc,
                    page,
                    pageSize,
                    ct);
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"API request failed: {ex.Message}";
                Console.WriteLine($"[Assigned.Index][HttpRequest] {ex}");
                result = new TaskPagedResult(Array.Empty<TaskWebApiModel>(), 0, page, pageSize);
            }
            catch (TaskCanceledException ex)
            {
                this.TempData["Error"] = "Request timed out.";
                Console.WriteLine($"[Assigned.Index][Timeout] {ex}");
                result = new TaskPagedResult(Array.Empty<TaskWebApiModel>(), 0, page, pageSize);
            }

            var vm = new AssignedTasksFilterVm
            {
                AssigneeUserId = assigneeUserId,
                IsCompleted = isCompleted,
                DueBefore = dueBefore,
                DueAfter = dueAfter,
                SortBy = sortBy,
                Desc = desc,
                Page = page,
                PageSize = pageSize,
                OnlyOverdue = onlyOverdue,
                FromFilter = true, // on this render we consider it came from filtering
                Result = result,
            };

            return this.View(vm);
        }

        // POST /Assigned/Toggle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(
            int id,
            bool isCompleted,
            string? assigneeUserId,
            bool? isCompletedFilter,
            DateTime? dueBefore,
            DateTime? dueAfter,
            string sortBy = "dueUtc",
            bool desc = false,
            int page = 1,
            int pageSize = 20,
            bool onlyOverdue = false,
            CancellationToken ct = default)
        {
            // consume 'page' to satisfy IDE0060 (we always redirect to page=1 after toggle)
            _ = page;

            try
            {
                // 1) Try light PATCH
                _ = await this.tasks.SetStatusAsync(id, isCompleted, ct);

                // 2) Verify by re-fetching
                var dto = await this.tasks.GetByIdAsync(id, ct);

                if (dto is null)
                {
                    this.TempData["Error"] = "Task not found.";
                }
                else if (dto.IsCompleted != isCompleted)
                {
                    // Fallback to full PUT (robust path)
                    var ok = await this.tasks.UpdateAsync(
                        id: dto.Id,
                        title: dto.Title,
                        description: dto.Description,
                        dueUtc: dto.DueUtc,
                        isCompleted: isCompleted,
                        assigneeUserId: dto.AssigneeUserId,
                        todoListId: dto.TodoListId,
                        ct: ct);

                    this.TempData[ok ? "Ok" : "Error"] = ok ? "Status updated." : "Task not found.";
                }
                else
                {
                    // PATCH worked and the re-fetch confirms it
                    this.TempData["Ok"] = "Status updated.";
                }
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"API request failed: {ex.Message}";
                Console.WriteLine($"[Assigned.Toggle][HttpRequest] {ex}");
            }
            catch (TaskCanceledException ex)
            {
                this.TempData["Error"] = "Request timed out.";
                Console.WriteLine($"[Assigned.Toggle][Timeout] {ex}");
            }

            assigneeUserId = this.NormalizeAssignee(assigneeUserId);

            // Redirect back with preserved filters and a cache-buster to force fresh data
            return this.RedirectToAction(
                nameof(this.Index),
                this.BuildRoute(
                    assigneeUserId,
                    isCompletedFilter,
                    dueBefore,
                    dueAfter,
                    sortBy,
                    desc,
                    1,               // after toggle go to first page to avoid empty pages
                    pageSize,
                    onlyOverdue,
                    true,            // fromFilter
                    DateTime.UtcNow.Ticks));
        }

        // POST /Assigned/Assign (reassign)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(
            int id,
            string? newAssigneeUserId,
            string? assigneeUserId,
            bool? isCompleted,
            DateTime? dueBefore,
            DateTime? dueAfter,
            string sortBy = "dueUtc",
            bool desc = false,
            int page = 1,
            int pageSize = 20,
            bool onlyOverdue = false,
            CancellationToken ct = default)
        {
            // consume 'page' to satisfy IDE0060; we forward the current page in redirect below
            _ = page;

            try
            {
                var ok = await this.tasks.SetAssigneeAsync(
                    id,
                    string.IsNullOrWhiteSpace(newAssigneeUserId) ? null : newAssigneeUserId.Trim(),
                    ct);

                this.TempData[ok ? "Ok" : "Error"] = ok ? "Assignee changed." : "Task not found.";
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"API request failed: {ex.Message}";
                Console.WriteLine($"[Assigned.Assign][HttpRequest] {ex}");
            }
            catch (TaskCanceledException ex)
            {
                this.TempData["Error"] = "Request timed out.";
                Console.WriteLine($"[Assigned.Assign][Timeout] {ex}");
            }

            assigneeUserId = this.NormalizeAssignee(assigneeUserId);

            return this.RedirectToAction(
                nameof(this.Index),
                this.BuildRoute(
                    assigneeUserId,
                    isCompleted,
                    dueBefore,
                    dueAfter,
                    sortBy,
                    desc,
                    page,
                    pageSize,
                    onlyOverdue,
                    true,
                    DateTime.UtcNow.Ticks));
        }

        // ---- helpers ----
        private string NormalizeAssignee(string? assigneeUserId)
        {
            if (string.IsNullOrWhiteSpace(assigneeUserId))
            {
                if (this.User?.Identity?.IsAuthenticated ?? false)
                {
                    var id = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        return id;
                    }
                }

                return this.cfg["DemoAssigneeUserId"] ?? "demo";
            }

            return assigneeUserId.Trim();
        }

        private object BuildRoute(
            string assigneeUserId,
            bool? isCompleted,
            DateTime? dueBefore,
            DateTime? dueAfter,
            string sortBy,
            bool desc,
            int page,
            int pageSize,
            bool onlyOverdue = false,
            bool fromFilter = true,
            long? cb = null) // cache-buster
        {
            return new
            {
                assigneeUserId,
                isCompleted,
                dueBefore = dueBefore?.ToString("o"),
                dueAfter = dueAfter?.ToString("o"),
                sortBy,
                desc,
                page,
                pageSize,
                onlyOverdue,
                fromFilter,
                cb,
            };
        }
    }
}
