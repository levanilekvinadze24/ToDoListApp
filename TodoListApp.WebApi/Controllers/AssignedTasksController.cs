// PATH: TodoListApp.WebApi/Controllers/AssignedTasksController.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.Services.Database.Entities;
using TodoListApp.Services.Database.Services;
using TodoListApp.WebApi.Models.TodoLists.Tasks;
using TodoListApp.WebApi.Services;

namespace TodoListApp.WebApi.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/tasks")]
    public sealed class AssignedTasksController : ControllerBase
    {
        private static readonly HashSet<string> AllowedSort =
            new(StringComparer.OrdinalIgnoreCase) { "dueUtc", "createdUtc", "title" };

        private readonly ITaskDatabaseService svc;
        private readonly IUserLookupService users;

        public AssignedTasksController(ITaskDatabaseService svc, IUserLookupService users)
        {
            this.svc = svc;
            this.users = users;
        }

        // GET /api/tasks?assigneeUserId=&isCompleted=&dueBefore=&dueAfter=&sortBy=&desc=&page=&pageSize=
        [HttpGet]
        [AllowAnonymous] // DEV-only — UIიდან როცა JWT იმუშავებს, მოაშორე
        [ProducesResponseType(typeof(PagedResult<TaskDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<PagedResult<TaskDto>>> GetAssigned(
            [FromQuery] string? assigneeUserId,
            [FromQuery] bool? isCompleted,
            [FromQuery] DateTime? dueBefore,
            [FromQuery] DateTime? dueAfter,
            [FromQuery] string? sortBy = "dueUtc",
            [FromQuery] bool desc = false,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
        {
            assigneeUserId ??= this.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(assigneeUserId))
            {
                return this.BadRequest("Query 'assigneeUserId' is required.");
            }

            page = page < 1 ? 1 : page;
            pageSize = pageSize < 1 ? 20 : (pageSize > 100 ? 100 : pageSize);

            sortBy ??= "dueUtc";
            if (!AllowedSort.Contains(sortBy))
            {
                return this.BadRequest("Allowed sortBy: dueUtc | title | createdUtc.");
            }

            var (items, total) = await this.svc.GetAssignedPagedAsync(
                assigneeUserId.Trim(), isCompleted, dueBefore, dueAfter, sortBy, desc, page, pageSize, ct)
                .ConfigureAwait(false);

            var dtos = items.Select(this.ToDto).ToList();

            return this.Ok(new PagedResult<TaskDto>
            {
                Items = dtos,
                Total = total,
                Page = page,
                PageSize = pageSize,
            });
        }

        // GET /api/tasks/{id}
        [HttpGet("{id:int}", Name = "TaskById")]
        [AllowAnonymous] // DEV-only — საბოლოოდ ამოიღე
        [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<TaskDto>> GetById(int id, CancellationToken ct)
        {
            var e = await this.svc.GetByIdAsync(id, ct).ConfigureAwait(false);
            return e is null ? this.NotFound() : this.Ok(this.ToDto(e));
        }

        // PUT /api/tasks/{id}
        [HttpPut("{id:int}")]
        [AllowAnonymous] // DEV-only
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateTaskRequest req, CancellationToken ct)
        {
            if (req is null || string.IsNullOrWhiteSpace(req.Title))
            {
                return this.BadRequest("Title is required.");
            }

            // ★ ნებადართულია null (ანუ გაუასაინება); ვამოწმებთ მხოლოდ მაშინ, როცა აქვს მნიშვნელობა
            if (!string.IsNullOrWhiteSpace(req.AssigneeUserId) &&
                !await this.users.ExistsByIdAsync(req.AssigneeUserId, ct).ConfigureAwait(false))
            {
                return this.BadRequest("Assignee user not found.");
            }

            var ok = await this.svc.UpdateAsync(
                id, req.Title, req.Description, req.DueUtc, req.IsCompleted, req.AssigneeUserId, ct)
                .ConfigureAwait(false);

            return ok ? this.NoContent() : this.NotFound();
        }

        // DELETE /api/tasks/{id}
        [HttpDelete("{id:int}")]
        [AllowAnonymous] // DEV-only
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var ok = await this.svc.DeleteAsync(id, ct).ConfigureAwait(false);
            return ok ? this.NoContent() : this.NotFound();
        }

        // PATCH /api/tasks/{id}/status
        [HttpPatch("{id:int}/status")]
        [AllowAnonymous] // DEV-only
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> SetStatus(int id, [FromBody] UpdateTaskStatusRequest req, CancellationToken ct)
        {
            if (req is null)
            {
                return this.BadRequest();
            }

            var ok = await this.svc.SetCompletedAsync(id, req.isCompleted, ct).ConfigureAwait(false);
            return ok ? this.NoContent() : this.NotFound();
        }

        // PATCH /api/tasks/{id}/assignee
        [HttpPatch("{id:int}/assignee")]
        [AllowAnonymous] // DEV-only
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> SetAssignee(int id, [FromBody] UpdateTaskAssigneeRequest body, CancellationToken ct = default)
        {
            if (body is null)
            {
                return this.BadRequest("Body required.");
            }

            // ★ თუ მოსდის null ან ცარიელი – ეს ნიშნავს “გაანულე ასაინი” → არ ვამოწმებთ არსებობას
            if (!string.IsNullOrWhiteSpace(body.assigneeUserId) &&
                !await this.users.ExistsByIdAsync(body.assigneeUserId, ct).ConfigureAwait(false))
            {
                return this.BadRequest("Assignee user not found.");
            }

            var ok = await this.svc.SetAssigneeAsync(id, body.assigneeUserId, ct).ConfigureAwait(false);
            return ok ? this.NoContent() : this.NotFound();
        }

        // -------- helpers --------
        private TaskDto ToDto(TaskEntity e) => new()
        {
            Id = e.Id,
            TodoListId = e.TodoListId,
            Title = e.Title,
            Description = e.Description,
            DueUtc = e.DueUtc,
            IsCompleted = e.IsCompleted,
            AssigneeUserId = e.AssigneeUserId,
        };
    }

    public sealed record UpdateTaskAssigneeRequest(string? assigneeUserId);

    public sealed record UpdateTaskStatusRequest(bool isCompleted);
}
