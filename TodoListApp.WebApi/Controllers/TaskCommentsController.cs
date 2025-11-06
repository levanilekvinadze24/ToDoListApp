// PATH: TodoListApp.WebApi/Controllers/TaskCommentsController.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.Services.Database.Data;
using TodoListApp.Services.Database.Entities;
using TodoListApp.WebApi.Models.Comments;
using TodoListApp.WebApi.Services;

namespace TodoListApp.WebApi.Controllers;

[ApiController]
[Route("api/tasks/{taskId:int}/comments")]
[Authorize]
public sealed class TaskCommentsController : ControllerBase
{
    private readonly TodoListDbContext db;
    private readonly ITodoListAccessService access;

    public TaskCommentsController(TodoListDbContext db, ITodoListAccessService access)
    {
        this.db = db;
        this.access = access;
    }

    private static CommentDto Map(CommentEntity e) => new()
    {
        Id = e.Id,
        Text = e.Text,
        AuthorUserId = e.AuthorUserId,
        CreatedUtc = e.CreatedUtc,
        UpdatedUtc = e.UpdatedUtc,
    };

    [HttpGet] // US22
    public async Task<ActionResult<IEnumerable<CommentDto>>> GetAll(int taskId, CancellationToken ct)
    {
        var task = await this.db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, ct);
        if (task is null)
        {
            return this.NotFound();
        }

        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        if (!await this.access.CanViewAsync(task.TodoListId, userId, ct))
        {
            return this.Forbid();
        }

        var items = await this.db.Comments
            .Where(c => c.TaskId == taskId)
            .OrderBy(c => c.CreatedUtc)
            .Select(c => Map(c))
            .ToListAsync(ct);

        return this.Ok(items);
    }

    [HttpPost] // US23
    public async Task<ActionResult<CommentDto>> Add(int taskId, [FromBody] AddCommentRequest req, CancellationToken ct)
    {
        if (req is null || string.IsNullOrWhiteSpace(req.text))
        {
            return this.BadRequest("Text is required.");
        }

        var task = await this.db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId, ct);
        if (task is null)
        {
            return this.NotFound();
        }

        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        if (!await this.access.CanEditAsync(task.TodoListId, userId, ct))
        {
            return this.Forbid();
        }

        var entity = new CommentEntity
        {
            TaskId = taskId,
            Text = req.text.Trim(),
            AuthorUserId = userId,
            CreatedUtc = DateTime.UtcNow,
        };

        _ = this.db.Comments.Add(entity);
        _ = await this.db.SaveChangesAsync(ct);

        return this.CreatedAtAction(nameof(this.GetAll), new { taskId }, Map(entity));
    }

    [HttpPut("{commentId:int}")] // US25 (author-only edit; adjust if you want owners too)
    public async Task<IActionResult> Update(int taskId, int commentId, [FromBody] UpdateCommentRequest req, CancellationToken ct)
    {
        if (req is null || string.IsNullOrWhiteSpace(req.text))
        {
            return this.BadRequest("Text is required.");
        }

        var entity = await this.db.Comments.Include(c => c.Task).FirstOrDefaultAsync(c => c.TaskId == taskId && c.Id == commentId, ct);
        if (entity is null)
        {
            return this.NotFound();
        }

        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        if (!string.Equals(entity.AuthorUserId, userId, StringComparison.OrdinalIgnoreCase))
        {
            return this.Forbid();
        }

        if (!await this.access.CanViewAsync(entity.Task.TodoListId, userId, ct))
        {
            return this.Forbid();
        }

        entity.Text = req.text.Trim();
        entity.UpdatedUtc = DateTime.UtcNow;

        _ = await this.db.SaveChangesAsync(ct);
        return this.NoContent();
    }

    [HttpDelete("{commentId:int}")] // US24 (author-only delete; adjust if you want owners too)
    public async Task<IActionResult> Delete(int taskId, int commentId, CancellationToken ct)
    {
        var entity = await this.db.Comments.Include(c => c.Task).FirstOrDefaultAsync(c => c.TaskId == taskId && c.Id == commentId, ct);
        if (entity is null)
        {
            return this.NotFound();
        }

        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        if (!string.Equals(entity.AuthorUserId, userId, StringComparison.OrdinalIgnoreCase))
        {
            return this.Forbid();
        }

        if (!await this.access.CanViewAsync(entity.Task.TodoListId, userId, ct))
        {
            return this.Forbid();
        }

        _ = this.db.Comments.Remove(entity);
        _ = await this.db.SaveChangesAsync(ct);
        return this.NoContent();
    }
}
