// PATH: TodoListApp.WebApi/Controllers/TasksController.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.Services.Database.Services;
using TodoListApp.WebApi.Dtos.Tasks;                                  // TaskUpdateDto
using TodoListApp.WebApi.Services;
using ApiTaskDto = TodoListApp.WebApi.Dtos.TaskDto;                   // API DTO
using ModelsTasks = TodoListApp.WebApi.Models.TodoLists.Tasks;         // PagedResult, CreateTaskRequest

namespace TodoListApp.WebApi.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/todolists/{listId:int}/tasks")]
    public sealed class TasksController : ControllerBase
    {
        private readonly ITaskDatabaseService svc;
        private readonly ITodoListAccessService access;

        public TasksController(ITaskDatabaseService svc, ITodoListAccessService access)
        {
            this.svc = svc ?? throw new ArgumentNullException(nameof(svc));
            this.access = access ?? throw new ArgumentNullException(nameof(access));
        }

        private string GetUserId() =>
            this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<ModelsTasks.PagedResult<ApiTaskDto>>> GetByList(
            int listId, int page = 1, int pageSize = 20, CancellationToken ct = default)
        {
            var userId = this.GetUserId();
            if (!await this.access.CanViewAsync(listId, userId, ct))
            {
                return this.Forbid();
            }

            var (items, total) = await this.svc.GetByListPagedAsync(listId, page, pageSize, ct);

            var dtos = items.Select(t => new ApiTaskDto
            {
                Id = t.Id,
                TodoListId = t.TodoListId,
                Title = t.Title,
                Description = t.Description,
                DueUtc = t.DueUtc,
                IsCompleted = t.IsCompleted,
                AssigneeUserId = t.AssigneeUserId,
                CreatedUtc = t.CreatedUtc,
            }).ToList();

            return this.Ok(new ModelsTasks.PagedResult<ApiTaskDto>
            {
                Items = dtos,
                Total = total,
                Page = page,
                PageSize = pageSize,
            });
        }

        // Renamed to avoid conflict with AssignedTasksController route name
        [HttpGet("{id:int}", Name = "TaskByIdInList")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiTaskDto>> GetById(int listId, int id, CancellationToken ct)
        {
            var userId = this.GetUserId();
            if (!await this.access.CanViewAsync(listId, userId, ct))
            {
                return this.Forbid();
            }

            var e = await this.svc.GetByIdAsync(id, ct);
            if (e is null || e.TodoListId != listId)
            {
                return this.NotFound();
            }

            var dto = new ApiTaskDto
            {
                Id = e.Id,
                TodoListId = e.TodoListId,
                Title = e.Title,
                Description = e.Description,
                DueUtc = e.DueUtc,
                IsCompleted = e.IsCompleted,
                AssigneeUserId = e.AssigneeUserId,
                CreatedUtc = e.CreatedUtc,
            };

            return this.Ok(dto);
        }

        // NEW: non-throwing probe for Edit permission (always 200 OK with { canEdit: bool })
        [HttpGet("{id:int}/can-edit")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<object>> CanEdit(int listId, int id, CancellationToken ct)
        {
            var userId = this.GetUserId();

            // Ensure task exists and belongs to list (avoid leaking existence across lists)
            var e = await this.svc.GetByIdAsync(id, ct);
            if (e is null || e.TodoListId != listId)
            {
                return this.NotFound();
            }

            // Owner or Editor can edit
            var can = await this.access.IsOwnerOrEditorAsync(listId, userId, ct);
            return this.Ok(new { canEdit = can });
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<ApiTaskDto>> Create(
            int listId, [FromBody] ModelsTasks.CreateTaskRequest req, CancellationToken ct)
        {
            if (req is null || string.IsNullOrWhiteSpace(req.Title))
            {
                return this.BadRequest("Title is required.");
            }

            var currentUserId = this.GetUserId();
            if (!await this.access.CanEditAsync(listId, currentUserId, ct))
            {
                return this.StatusCode(
                    StatusCodes.Status403Forbidden,
                    new { message = "You don’t have permission to edit tasks for this list." });
            }

            var assigneeId = string.IsNullOrWhiteSpace(req.AssigneeUserId)
                ? currentUserId
                : req.AssigneeUserId;

            var e = await this.svc.CreateAsync(listId, req.Title, req.Description, req.DueUtc, assigneeId, ct);

            var dto = new ApiTaskDto
            {
                Id = e.Id,
                TodoListId = e.TodoListId,
                Title = e.Title,
                Description = e.Description,
                DueUtc = e.DueUtc,
                IsCompleted = e.IsCompleted,
                AssigneeUserId = e.AssigneeUserId,
                CreatedUtc = e.CreatedUtc,
            };

            // Use the renamed route
            return this.CreatedAtRoute("TaskByIdInList", new { listId, id = dto.Id }, dto);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ApiTaskDto>> Update(
            int listId, int id, [FromBody] TaskUpdateDto req, CancellationToken ct)
        {
            if (req is null)
            {
                return this.BadRequest("Body is required.");
            }

            var currentUserId = this.GetUserId();
            if (!await this.access.CanEditAsync(listId, currentUserId, ct))
            {
                return this.StatusCode(
                    StatusCodes.Status403Forbidden,
                    new { message = "You don’t have permission to edit tasks for this list." });
            }

            var existing = await this.svc.GetByIdAsync(id, ct);
            if (existing is null)
            {
                return this.NotFound();
            }

            if (existing.TodoListId != listId)
            {
                return this.BadRequest("Task does not belong to this list.");
            }

            var ok = await this.svc.UpdateAsync(
                id,
                req.Title,
                req.Description,
                req.DueUtc,
                req.IsCompleted,
                req.AssigneeUserId,
                ct);

            if (!ok)
            {
                return this.NotFound();
            }

            var updated = await this.svc.GetByIdAsync(id, ct);
            if (updated is null || updated.TodoListId != listId)
            {
                return this.NotFound();
            }

            var dto = new ApiTaskDto
            {
                Id = updated.Id,
                TodoListId = updated.TodoListId,
                Title = updated.Title,
                Description = updated.Description,
                DueUtc = updated.DueUtc,
                IsCompleted = updated.IsCompleted,
                AssigneeUserId = updated.AssigneeUserId,
                CreatedUtc = updated.CreatedUtc,
            };

            return this.Ok(dto);
        }

        // Can the current user create/edit tasks in this list?
        [HttpGet("can-create")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> CanCreate(int listId, CancellationToken ct)
        {
            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var canEdit = await this.access.CanEditAsync(listId, userId, ct);
            return this.Ok(new { canEdit });
        }
    }
}
