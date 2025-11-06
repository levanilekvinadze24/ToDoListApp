using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.Services.Database.Services;
using TodoListApp.WebApi.Models.TodoLists;
using TodoListApp.WebApi.Services;

namespace TodoListApp.WebApi.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/todolists")]
    public sealed class TodoListsController : ControllerBase
    {
        private readonly ITodoListDatabaseService svc;
        private readonly ITodoListAccessService access;

        public TodoListsController(ITodoListDatabaseService svc, ITodoListAccessService access)
        {
            this.svc = svc;
            this.access = access;
        }

        // GET /api/todolists?page=1&pageSize=20
        [HttpGet]
        [AllowAnonymous] // DEV-only — remove when JWT is used from UI
        [ProducesResponseType(typeof(PagedResult<TodoListDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResult<TodoListDto>>> Get(int page = 1, int pageSize = 20, CancellationToken ct = default)
        {
            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                return this.BadRequest("Invalid paging.");
            }

            var (items, total) = await this.svc.GetPagedAsync(page, pageSize, ct).ConfigureAwait(false);

            var dtos = items.Select(e => new TodoListDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                CreatedUtc = e.CreatedUtc,
            }).ToList();

            return this.Ok(new PagedResult<TodoListDto>
            {
                Items = dtos,
                Total = total,
                Page = page,
                PageSize = pageSize,
            });
        }

        // GET /api/todolists/accessible?page=&pageSize=
        [HttpGet("accessible")]
        [ProducesResponseType(typeof(PagedResult<TodoListDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResult<TodoListDto>>> GetAccessible(int page = 1, int pageSize = 20, CancellationToken ct = default)
        {
            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                return this.BadRequest("Invalid paging.");
            }

            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var (items, total) = await this.svc.GetAccessiblePagedAsync(userId, page, pageSize, ct).ConfigureAwait(false);

            var dtos = items.Select(e => new TodoListDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                CreatedUtc = e.CreatedUtc,
            }).ToList();

            return this.Ok(new PagedResult<TodoListDto>
            {
                Items = dtos,
                Total = total,
                Page = page,
                PageSize = pageSize,
            });
        }

        // NEW: owner probe used by WebApp to decide whether to show Sharing UI
        // GET /api/todolists/{id}/can-manage-shares
        [HttpGet("{id:int}/can-manage-shares")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> CanManageShares(int id, CancellationToken ct = default)
        {
            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var can = await this.access.IsOwnerAsync(id, userId, ct);

            // Simple, stable shape the WebApp can read
            return this.Ok(new { canManageShares = can });
        }

        // GET /api/todolists/{id}
        [HttpGet("{id:int}", Name = "TodoListById")]
        [AllowAnonymous] // DEV-only
        [ProducesResponseType(typeof(TodoListDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TodoListDto>> GetById(int id, CancellationToken ct = default)
        {
            var e = await this.svc.GetByIdAsync(id, ct).ConfigureAwait(false);
            if (e is null)
            {
                return this.NotFound();
            }

            return this.Ok(new TodoListDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                CreatedUtc = e.CreatedUtc,
            });
        }

        // POST /api/todolists
        [HttpPost]
        [AllowAnonymous] // DEV-only
        [ProducesResponseType(typeof(TodoListDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TodoListDto>> Create([FromBody] CreateTodoListRequest req, CancellationToken ct = default)
        {
            if (req is null || string.IsNullOrWhiteSpace(req.Title))
            {
                return this.BadRequest("Title is required.");
            }

            var ownerId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var e = ownerId is null
                ? await this.svc.CreateAsync(req.Title, req.Description, ct).ConfigureAwait(false)
                : await this.svc.CreateAsync(req.Title, req.Description, ownerId, ct).ConfigureAwait(false);

            var dto = new TodoListDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                CreatedUtc = e.CreatedUtc,
            };

            return this.CreatedAtRoute("TodoListById", new { id = dto.Id }, dto);
        }

        // PUT /api/todolists/{id}
        [HttpPut("{id:int}")]
        [AllowAnonymous] // DEV-only
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateTodoListRequest req, CancellationToken ct = default)
        {
            if (req is null || string.IsNullOrWhiteSpace(req.Title))
            {
                return this.BadRequest("Title is required.");
            }

            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            if (!await this.access.IsOwnerAsync(id, userId, ct))
            {
                return this.StatusCode(
                    StatusCodes.Status403Forbidden,
                    new { message = "Only the list owner can edit the list name and description." });
            }

            var ok = await this.svc.UpdateAsync(id, req.Title, req.Description, ct).ConfigureAwait(false);
            return ok ? this.NoContent() : this.NotFound();
        }

        // DELETE /api/todolists/{id}
        [HttpDelete("{id:int}")]
        [AllowAnonymous] // DEV-only
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
        {
            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            if (!await this.access.IsOwnerAsync(id, userId, ct))
            {
                // ✅ Use delete-specific message
                return this.StatusCode(
                    StatusCodes.Status403Forbidden,
                    new { message = "Only the list owner can delete this list." });
            }

            var ok = await this.svc.DeleteAsync(id, ct).ConfigureAwait(false);
            return ok ? this.NoContent() : this.NotFound();
        }
    }
}
