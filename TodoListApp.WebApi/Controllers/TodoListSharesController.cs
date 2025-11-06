// PATH: TodoListApp.WebApi/Controllers/TodoListSharesController.cs
using System.Data.Common;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.Services.Database.Data;
using TodoListApp.Services.Database.Entities;
using TodoListApp.WebApi.Services;
using ShareRole = TodoListApp.Services.Database.Entities.TodoListShareRole;

namespace TodoListApp.WebApi.Controllers;

[Authorize]
[ApiController]
[Route("api/todolists/{listId:int}/shares")]
public sealed class TodoListSharesController : ControllerBase
{
    private readonly TodoListDbContext db;
    private readonly ITodoListAccessService access;
    private readonly IUserLookupService users;
    private readonly ILogger<TodoListSharesController> logger;

    public TodoListSharesController(
        TodoListDbContext db,
        ITodoListAccessService access,
        IUserLookupService users,
        ILogger<TodoListSharesController> logger)
    {
        this.db = db;
        this.access = access;
        this.users = users;
        this.logger = logger;
    }

    private string CurrentUserId => this.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public sealed record ShareDto(
        int id,
        int todoListId,
        string userId,
        ShareRole role,
        string? userName,
        string? email);

    public sealed record AddShareRequest(string? UserId, string? UserEmail, ShareRole Role);

    public sealed record UpdateShareRoleRequest(ShareRole Role);

    private async Task<bool> CanReadListAsync(int listId, string userId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        var owned = await this.db.TodoLists
            .AsNoTracking()
            .AnyAsync(t => t.Id == listId && t.OwnerUserId == userId, ct);
        if (owned)
        {
            return true;
        }

        var shared = await this.db.TodoListShares
            .AsNoTracking()
            .AnyAsync(s => s.TodoListId == listId && s.UserId == userId, ct);

        return shared;
    }

    // --------- GET (defensive) ---------
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ShareDto>>> GetAll(int listId, CancellationToken ct)
    {
        var canView = await this.CanReadListAsync(listId, this.CurrentUserId, ct);
        if (!canView)
        {
            return this.Forbid();
        }

        var entities = await this.db.TodoListShares
            .AsNoTracking()
            .Where(s => s.TodoListId == listId)
            .OrderBy(s => s.UserId)
            .ToListAsync(ct);

        if (entities.Count == 0)
        {
            return this.Ok(Array.Empty<ShareDto>());
        }

        // Try to enrich with emails; don’t fail the endpoint if lookup has issues.
        var ids = entities
            .Select(e => e.UserId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .ToList();

        Dictionary<string, string> emailMap = new(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (ids.Count > 0)
            {
                emailMap = await this.users.GetUserEmailsByIdsAsync(ids, ct) ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        } // never swallow cancellation
        catch (HttpRequestException ex)
        {
            this.logger.LogWarning(ex, "User email lookup failed (HTTP) for list {ListId}. Returning shares without emails.", listId);
        }
        catch (DbException ex)
        {
            this.logger.LogWarning(ex, "User email lookup failed (DB) for list {ListId}. Returning shares without emails.", listId);
        }
        catch (InvalidOperationException ex)
        {
            this.logger.LogWarning(ex, "User email lookup failed (InvalidOperation) for list {ListId}. Returning shares without emails.", listId);
        }

        var list = entities.Select(e => new ShareDto(
            id: e.Id,
            todoListId: e.TodoListId,
            userId: e.UserId,
            role: e.Role,
            userName: null, // hook up when you add username lookup
            email: emailMap.TryGetValue(e.UserId, out var em) ? em : null));

        return this.Ok(list);
    }

    // --------- POST (owner only) ---------
    [HttpPost]
    public async Task<ActionResult<ShareDto>> Add(int listId, [FromBody] AddShareRequest req, CancellationToken ct)
    {
        if (!await this.access.IsOwnerAsync(listId, this.CurrentUserId, ct))
        {
            return this.StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Only the list owner can manage sharing." });
        }

        if (req is null)
        {
            return this.BadRequest("Body is required.");
        }

        string? userId = req.UserId;
        if (string.IsNullOrWhiteSpace(userId))
        {
            if (string.IsNullOrWhiteSpace(req.UserEmail))
            {
                var vpd = new ValidationProblemDetails
                {
                    Title = "One or more validation errors occurred.",
                    Status = StatusCodes.Status400BadRequest,
                };
                vpd.Errors.Add("UserEmail", new[]
                {
                    "The UserEmail field is required.",
                });
                return this.ValidationProblem(vpd);
            }

            userId = await this.users.GetUserIdByEmailAsync(req.UserEmail.Trim(), ct);
            if (string.IsNullOrEmpty(userId))
            {
                return this.BadRequest($"User with email '{req.UserEmail}' not found.");
            }
        }

        var existing = await this.db.TodoListShares
            .FirstOrDefaultAsync(s => s.TodoListId == listId && s.UserId == userId, ct);

        if (existing is null)
        {
            var e = new TodoListShareEntity
            {
                TodoListId = listId,
                UserId = userId!,
                Role = req.Role,
                CreatedUtc = DateTime.UtcNow,
            };
            _ = this.db.TodoListShares.Add(e);
            _ = await this.db.SaveChangesAsync(ct);

            var email = await this.users.GetUserEmailByIdAsync(userId!, ct);
            var dto = new ShareDto(e.Id, e.TodoListId, e.UserId, e.Role, null, email);
            return this.CreatedAtAction(nameof(this.GetAll), new { listId }, dto);
        }
        else
        {
            existing.Role = req.Role;
            _ = await this.db.SaveChangesAsync(ct);

            var email = await this.users.GetUserEmailByIdAsync(userId!, ct);
            var dto = new ShareDto(existing.Id, existing.TodoListId, existing.UserId, existing.Role, null, email);
            return this.Ok(dto);
        }
    }

    // --------- PATCH (owner only) ---------
    [HttpPatch("{shareId:int}")]
    public async Task<IActionResult> UpdateRole(int listId, int shareId, [FromBody] UpdateShareRoleRequest req, CancellationToken ct)
    {
        if (!await this.access.IsOwnerAsync(listId, this.CurrentUserId, ct))
        {
            return this.StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Only the list owner can manage sharing." });
        }

        var e = await this.db.TodoListShares.FirstOrDefaultAsync(s => s.Id == shareId && s.TodoListId == listId, ct);
        if (e is null)
        {
            return this.NotFound();
        }

        e.Role = req.Role;
        _ = await this.db.SaveChangesAsync(ct);
        return this.NoContent();
    }

    // --------- DELETE (owner only) ---------
    [HttpDelete("{shareId:int}")]
    public async Task<IActionResult> Delete(int listId, int shareId, CancellationToken ct)
    {
        if (!await this.access.IsOwnerAsync(listId, this.CurrentUserId, ct))
        {
            return this.StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "Only the list owner can manage sharing." });
        }

        var e = await this.db.TodoListShares.FirstOrDefaultAsync(s => s.Id == shareId && s.TodoListId == listId, ct);
        if (e is null)
        {
            return this.NotFound();
        }

        _ = this.db.TodoListShares.Remove(e);
        _ = await this.db.SaveChangesAsync(ct);
        return this.NoContent();
    }
}
