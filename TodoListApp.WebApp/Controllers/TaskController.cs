using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Models;
using TodoListApp.WebApp.Services.WebApi;
using CoreServices = TodoListApp.WebApp.Services; // IUserDirectoryWebApiService

namespace TodoListApp.WebApp.Controllers
{
    [Authorize]
    public sealed class TaskController : Controller
    {
        private readonly ITaskWebApiService tasks;
        private readonly CoreServices.IUserDirectoryWebApiService directory;

        public TaskController(
            ITaskWebApiService tasks,
            CoreServices.IUserDirectoryWebApiService directory)
        {
            this.tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
            this.directory = directory ?? throw new ArgumentNullException(nameof(directory));
        }

        // ===== Details =====
        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken ct)
        {
            try
            {
                var dto = await this.tasks.GetByIdAsync(id, ct);
                if (dto is null)
                {
                    this.TempData["Error"] = "Task not found.";
                    return this.RedirectToAction("Index", "Assigned");
                }

                // Resolve assignee email (best-effort)
                string? assigneeEmail = null;
                if (!string.IsNullOrWhiteSpace(dto.AssigneeUserId))
                {
                    try
                    {
                        var map = await this.directory.GetEmailsByIdsAsync(new[] { dto.AssigneeUserId }, ct);
                        if (map is not null)
                        {
                            _ = map.TryGetValue(dto.AssigneeUserId, out assigneeEmail);
                        }
                    }
                    catch (HttpRequestException) { /* ignore lookup failure */ }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                }

                var vm = new TaskDetailsVm
                {
                    Id = dto.Id,
                    TodoListId = dto.TodoListId,
                    Title = dto.Title,
                    Description = dto.Description,
                    IsCompleted = dto.IsCompleted,
                    DueUtc = dto.DueUtc,
                    AssigneeUserId = dto.AssigneeUserId,
                    Tags = await this.tasks.GetTagsByTaskAsync(id, ct),
                    Comments = await this.tasks.GetCommentsByTaskAsync(id, ct),
                };

                this.ViewBag.AssigneeEmail = assigneeEmail;
                return this.View(vm);
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"Cannot open task: {ex.Message}";
                return this.RedirectToAction("Index", "Assigned");
            }
        }

        // ===== Create (GET) =====
        [HttpGet("Task/Create")]
        public async Task<IActionResult> Create(int listId, CancellationToken ct)
        {
            if (listId <= 0)
            {
                this.TempData["Error"] = "List id is required.";
                return this.RedirectToAction("Index", "TodoList");
            }

            try
            {
                var can = await this.tasks.CanCreateInListAsync(listId, ct);
                if (!can)
                {
                    this.TempData["Error"] = "you are viewer and cant create task";
                    return this.RedirectToAction("Tasks", "TodoList", new { listId });
                }
            }
            catch (HttpRequestException)
            {
            }
            catch (OperationCanceledException)
            {
                throw;
            }

            return this.View(new TaskCreateVm { TodoListId = listId });
        }

        // ===== Create (POST) =====
        [HttpPost("Task/Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TaskCreateVm vm, CancellationToken ct)
        {
            if (!this.ModelState.IsValid)
            {
                return this.View(vm);
            }

            try
            {
                try
                {
                    var can = await this.tasks.CanCreateInListAsync(vm.TodoListId, ct);
                    if (!can)
                    {
                        this.TempData["Error"] = "you are viewer and cant create task";
                        return this.RedirectToAction("Tasks", "TodoList", new { listId = vm.TodoListId });
                    }
                }
                catch (HttpRequestException)
                {
                }
                catch (OperationCanceledException)
                {
                    throw;
                }

                _ = await this.tasks.CreateAsync(
                    vm.TodoListId,
                    vm.Title,
                    vm.Description,
                    vm.DueUtc,
                    vm.AssigneeUserId,
                    ct);

                this.TempData["Ok"] = "Task created.";
                return this.RedirectToAction("Tasks", "TodoList", new { listId = vm.TodoListId });
            }
            catch (HttpRequestException ex)
            {
                var msg = string.IsNullOrWhiteSpace(ex.Message)
                    ? "you are viewer and cant create task"
                    : ex.Message;

                this.ModelState.AddModelError(string.Empty, msg);
                return this.View(vm);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        // ===== Edit (GET) =====
        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken ct)
        {
            try
            {
                var dto = await this.tasks.GetByIdAsync(id, ct);
                if (dto is null)
                {
                    return this.NotFound();
                }

                var canEdit = await this.tasks.CanEditAsync(dto.Id, dto.TodoListId, ct);
                if (!canEdit)
                {
                    this.TempData["Error"] = "You don’t have permission to edit tasks for this list.";
                    return this.RedirectToAction(nameof(this.Details), new { id = dto.Id });
                }

                var vm = new TaskEditVm
                {
                    Id = dto.Id,
                    TodoListId = dto.TodoListId,
                    Title = dto.Title,
                    Description = dto.Description,
                    DueUtc = dto.DueUtc,
                    IsCompleted = dto.IsCompleted,
                    AssigneeUserId = dto.AssigneeUserId,
                    Tags = await this.tasks.GetTagsByTaskAsync(id, ct),
                    Comments = await this.tasks.GetCommentsByTaskAsync(id, ct),
                };

                return this.View(vm);
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"Cannot open task for edit: {ex.Message}";
                return this.RedirectToAction("Index", "Assigned");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TaskEditVm vm, CancellationToken ct)
        {
            if (!this.ModelState.IsValid)
            {
                vm.Tags = await this.tasks.GetTagsByTaskAsync(vm.Id, ct);
                vm.Comments = await this.tasks.GetCommentsByTaskAsync(vm.Id, ct);
                return this.View(vm);
            }

            // Normalize DueUtc to UTC
            if (vm.DueUtc.HasValue)
            {
                var d = vm.DueUtc.Value;
                if (d.Kind == DateTimeKind.Unspecified)
                {
                    d = DateTime.SpecifyKind(d, DateTimeKind.Local);
                }

                vm.DueUtc = d.ToUniversalTime();
            }

            try
            {
                var ok = await this.tasks.UpdateAsync(
                    vm.Id, vm.Title, vm.Description, vm.DueUtc, vm.IsCompleted, vm.AssigneeUserId, vm.TodoListId, ct);

                this.TempData[ok ? "Ok" : "Error"] = ok ? "Task updated." : "Task not found.";
                return this.RedirectToAction("Tasks", "TodoList", new { listId = vm.TodoListId });
            }
            catch (HttpRequestException ex)
            {
                this.ModelState.AddModelError(string.Empty, $"API rejected the update: {ex.Message}");
                vm.Tags = await this.tasks.GetTagsByTaskAsync(vm.Id, ct);
                vm.Comments = await this.tasks.GetCommentsByTaskAsync(vm.Id, ct);
                return this.View(vm);
            }
        }

        // ===== Tags / Comments / Delete (unchanged) =====
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTag(int id, string? tagName, CancellationToken ct)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(tagName))
                {
                    await this.tasks.AddTagAsync(id, tagName.Trim(), ct);
                    this.TempData["Ok"] = "Tag added.";
                }
                else
                {
                    this.TempData["Error"] = "Tag name cannot be empty.";
                }
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"Failed to add tag: {ex.Message}";
            }

            return this.RedirectToAction(nameof(this.Edit), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveTag(int id, int tagId, CancellationToken ct)
        {
            try
            {
                await this.tasks.RemoveTagAsync(id, tagId, ct);
                this.TempData["Ok"] = "Tag removed.";
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"Failed to remove tag: {ex.Message}";
            }

            return this.RedirectToAction(nameof(this.Edit), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int id, string text, CancellationToken ct)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(text))
                {
                    _ = await this.tasks.AddCommentAsync(id, text.Trim(), ct);
                    this.TempData["Ok"] = "Comment added.";
                }
                else
                {
                    this.TempData["Error"] = "Comment text cannot be empty.";
                }
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"Failed to add comment: {ex.Message}";
            }

            return this.RedirectToAction(nameof(this.Edit), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int listId, CancellationToken ct)
        {
            try
            {
                var dto = await this.tasks.GetByIdAsync(id, ct);
                if (dto is null || dto.TodoListId != listId)
                {
                    this.TempData["Error"] = "Task not found.";
                    return this.RedirectToAction("Tasks", "TodoList", new { listId });
                }

                var canEdit = await this.tasks.CanEditAsync(id, dto.TodoListId, ct);
                if (!canEdit)
                {
                    this.TempData["Error"] = "viewer cant delete task";
                    return this.RedirectToAction("Tasks", "TodoList", new { listId });
                }

                var ok = await this.tasks.DeleteAsync(id, ct);
                this.TempData[ok ? "Ok" : "Error"] = ok ? "Task deleted." : "Task not found.";
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = string.IsNullOrWhiteSpace(ex.Message)
                    ? "viewer cant delete task"
                    : ex.Message;
            }

            return this.RedirectToAction("Tasks", "TodoList", new { listId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditComment(int id, int commentId, string text, CancellationToken ct)
        {
            try
            {
                var ok = await this.tasks.UpdateCommentAsync(id, commentId, (text ?? string.Empty).Trim(), ct);
                this.TempData[ok ? "Ok" : "Error"] = ok ? "Comment updated." : "Comment not found.";
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"Failed to update comment: {ex.Message}";
            }

            return this.RedirectToAction(nameof(this.Details), new { id });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int id, int commentId, CancellationToken ct)
        {
            try
            {
                var ok = await this.tasks.DeleteCommentAsync(id, commentId, ct);
                this.TempData[ok ? "Ok" : "Error"] = ok ? "Comment deleted." : "Comment not found.";
            }
            catch (HttpRequestException ex)
            {
                this.TempData["Error"] = $"Failed to delete comment: {ex.Message}";
            }

            return this.RedirectToAction(nameof(this.Details), new { id });
        }
    }
}
