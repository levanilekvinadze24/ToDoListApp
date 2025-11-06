using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.Services.Database.Data;
using TodoListApp.Services.Database.Entities;
using TodoListApp.WebApi.Models.Tags;

namespace TodoListApp.WebApi.Controllers
{
    [ApiController]
    [Route("api/tasks/{taskId:int}/tags")]
    [Authorize]
    public sealed class TaskTagsController : ControllerBase
    {
        private readonly TodoListDbContext db;

        public TaskTagsController(TodoListDbContext db) => this.db = db;

        // GET api/tasks/{taskId}/tags  (US17)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TagDto>>> Get(int taskId, CancellationToken ct)
        {
            var items = await this.db.TaskTags
                .Where(x => x.TaskId == taskId)
                .Select(x => new TagDto { Id = x.Tag.Id, Name = x.Tag.Name, UsageCount = 0 })
                .OrderBy(t => t.Name)
                .ToListAsync(ct);

            return this.Ok(items);
        }

        // POST api/tasks/{taskId}/tags  body: { tagName }  (US20)
        [HttpPost]
        public async Task<IActionResult> Add(int taskId, [FromBody] AddTagRequest req, CancellationToken ct)
        {
            var name = (req.TagName ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(name))
            {
                return this.BadRequest("TagName is required.");
            }

            var task = await this.db.Tasks.Include(t => t.TaskTags).FirstOrDefaultAsync(t => t.Id == taskId, ct);
            if (task is null)
            {
                return this.NotFound();
            }

            // find or create tag
            var tag = await this.db.Tags.FirstOrDefaultAsync(t => t.Name == name, ct);
            if (tag is null)
            {
                tag = new TagEntity { Name = name };
                _ = this.db.Tags.Add(tag);
                _ = await this.db.SaveChangesAsync(ct);
            }

            var already = await this.db.TaskTags.AnyAsync(x => x.TaskId == taskId && x.TagId == tag.Id, ct);
            if (!already)
            {
                _ = this.db.TaskTags.Add(new TaskTagEntity { TaskId = taskId, TagId = tag.Id });
                _ = await this.db.SaveChangesAsync(ct);
            }

            return this.NoContent();
        }

        // DELETE api/tasks/{taskId}/tags/{tagId}  (US21)
        [HttpDelete("{tagId:int}")]
        public async Task<IActionResult> Remove(int taskId, int tagId, CancellationToken ct)
        {
            var link = await this.db.TaskTags.FirstOrDefaultAsync(x => x.TaskId == taskId && x.TagId == tagId, ct);
            if (link is null)
            {
                return this.NotFound();
            }

            _ = this.db.TaskTags.Remove(link);
            _ = await this.db.SaveChangesAsync(ct);
            return this.NoContent();
        }
    }
}
