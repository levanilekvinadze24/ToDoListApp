// PATH: TodoListApp.WebApi/Controllers/TagsController.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.Services.Database.Data;
using TodoListApp.WebApi.Models.Tags;
using TodoListApp.WebApi.Services;
using TasksModels = TodoListApp.WebApi.Models.TodoLists.Tasks;

namespace TodoListApp.WebApi.Controllers
{
    [ApiController]
    [Route("api/tags")]
    [Authorize]
    public sealed class TagsController : ControllerBase
    {
        private readonly TodoListDbContext db;
        private readonly ITodoListAccessService access;

        public TagsController(TodoListDbContext db, ITodoListAccessService access)
        {
            this.db = db;
            this.access = access;
        }

        // GET api/tags  (US18) — only tags from lists visible to current user
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TagDto>>> GetAll(CancellationToken ct)
        {
            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            // list ids owned by user OR shared with user
            var visibleListIds = this.db.TodoLists.AsNoTracking()
                .Where(l => l.OwnerUserId == userId)
                .Select(l => l.Id)
                .Union(this.db.TodoListShares.AsNoTracking().Where(s => s.UserId == userId).Select(s => s.TodoListId));

            var items = await this.db.TaskTags
                .Where(tt => visibleListIds.Contains(tt.Task.TodoListId))
                .Select(tt => tt.Tag)
                .Distinct()
                .Select(t => new TagDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    UsageCount = t.TaskTags.Count,
                })
                .OrderBy(t => t.Name)
                .ToListAsync(ct);

            return this.Ok(items);
        }

        // GET api/tags/{tagId}/tasks?page=&pageSize=  (US19) — only tasks from visible lists
        [HttpGet("{tagId:int}/tasks")]
        public async Task<ActionResult<TasksModels.PagedResult<TasksModels.TaskDto>>> GetTasksByTag(
            int tagId, int page = 1, int pageSize = 10, CancellationToken ct = default)
        {
            if (page <= 0)
            {
                page = 1;
            }

            if (pageSize <= 0)
            {
                pageSize = 10;
            }

            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            var visibleListIds = this.db.TodoLists.AsNoTracking()
                .Where(l => l.OwnerUserId == userId)
                .Select(l => l.Id)
                .Union(this.db.TodoListShares.AsNoTracking().Where(s => s.UserId == userId).Select(s => s.TodoListId));

            var query = this.db.TaskTags
                .Where(tt => tt.TagId == tagId && visibleListIds.Contains(tt.Task.TodoListId))
                .Select(tt => tt.Task)
                .AsNoTracking()
                .OrderBy(t => t.DueUtc.HasValue ? 0 : 1)
                .ThenBy(t => t.DueUtc);

            var total = await query.CountAsync(ct);
            var tasks = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new TasksModels.TaskDto
                {
                    Id = t.Id,
                    TodoListId = t.TodoListId,
                    Title = t.Title,
                    Description = t.Description,
                    DueUtc = t.DueUtc,
                    IsCompleted = t.IsCompleted,
                    AssigneeUserId = t.AssigneeUserId,
                })
                .ToListAsync(ct);

            return this.Ok(new TasksModels.PagedResult<TasksModels.TaskDto>
            {
                Items = tasks,
                Total = total,
                Page = page,
                PageSize = pageSize,
            });
        }
    }
}
