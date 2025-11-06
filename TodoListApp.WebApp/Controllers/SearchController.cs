using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Models;
using TodoListApp.WebApp.Services.WebApi;

namespace TodoListApp.WebApp.Controllers
{
    [Authorize]
    public class SearchController : Controller
    {
        private readonly ITaskWebApiService taskWebApiService;

        public SearchController(ITaskWebApiService taskWebApiService)
        {
            this.taskWebApiService = taskWebApiService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(SearchTasksFilterVm filter, CancellationToken ct = default)
        {
            // CLEAR all TempData to remove any old notifications
            this.TempData.Clear();
            try
            {
                // Ensure we have an assignee user ID - this is crucial
                var assigneeUserId = filter.AssigneeUserId ?? this.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                // Debug: Check if user ID is being resolved
                if (string.IsNullOrEmpty(assigneeUserId))
                {
                    // REMOVED: TempData["Error"] = "Unable to determine user ID. Please make sure you're logged in.";
                    assigneeUserId = "demo-user"; // Fallback for testing
                }

                var result = await this.taskWebApiService.SearchTasksAsync(
                    title: filter.Title,
                    createdAfter: filter.CreatedAfter,
                    createdBefore: filter.CreatedBefore,
                    dueAfter: filter.DueAfter,
                    dueBefore: filter.DueBefore,
                    assigneeUserId: assigneeUserId,
                    page: filter.Page,
                    pageSize: filter.PageSize,
                    ct: ct);

                filter.Result = result;

                // REMOVED ALL notifications:
                // - Removed the "No tasks found" message
                // - Removed the "Found X tasks" success message
                return this.View(filter);
            }
            catch (HttpRequestException)
            {
                // REMOVED: TempData["Error"] = $"Search failed due to network error: {ex.Message}";

                // Return empty result
                filter.Result = new TaskPagedResult(
                    Array.Empty<TaskWebApiModel>(),
                    0,
                    filter.Page,
                    filter.PageSize);
                return this.View(filter);
            }
            catch (OperationCanceledException)
            {
                // REMOVED: this.TempData["Error"] = "Search was cancelled due to timeout.";

                // Return empty result
                filter.Result = new TaskPagedResult(
                    Array.Empty<TaskWebApiModel>(),
                    0,
                    filter.Page,
                    filter.PageSize);
                return this.View(filter);
            }
            catch (InvalidOperationException)
            {
                // REMOVED: this.TempData["Error"] = $"Search failed due to invalid operation: {ex.Message}";

                // Return empty result
                filter.Result = new TaskPagedResult(
                    Array.Empty<TaskWebApiModel>(),
                    0,
                    filter.Page,
                    filter.PageSize);
                return this.View(filter);
            }
        }

        [HttpPost]
        public IActionResult ApplyFilter(SearchTasksFilterVm filter)
        {
            // Reset to first page when applying new filters
            filter.Page = 1;
            return this.RedirectToAction(nameof(this.Index), filter);
        }

        [HttpPost]
        public IActionResult ClearFilter()
        {
            return this.RedirectToAction(nameof(this.Index), new SearchTasksFilterVm());
        }
    }
}
