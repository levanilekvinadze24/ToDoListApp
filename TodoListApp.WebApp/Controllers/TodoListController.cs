using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Models;
using CoreServices = TodoListApp.WebApp.Services;              // ITodoListWebApiService + IUserDirectoryWebApiService
using WebApiServices = TodoListApp.WebApp.Services.WebApi;     // ITaskWebApiService + IShareWebApiService

namespace TodoListApp.WebApp.Controllers;

[Authorize]
public sealed class TodoListController : Controller
{
    private readonly CoreServices.ITodoListWebApiService api;
    private readonly WebApiServices.ITaskWebApiService taskApi;
    private readonly WebApiServices.IShareWebApiService shareApi;
    private readonly CoreServices.IUserDirectoryWebApiService directory;

    public TodoListController(
        CoreServices.ITodoListWebApiService api,
        WebApiServices.ITaskWebApiService taskApi,
        WebApiServices.IShareWebApiService shareApi,
        CoreServices.IUserDirectoryWebApiService directory)
    {
        this.api = api ?? throw new ArgumentNullException(nameof(api));
        this.taskApi = taskApi ?? throw new ArgumentNullException(nameof(taskApi));
        this.shareApi = shareApi ?? throw new ArgumentNullException(nameof(shareApi));
        this.directory = directory ?? throw new ArgumentNullException(nameof(directory));
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        try
        {
            var model = await this.api.GetAccessiblePagedAsync(page, pageSize, ct);
            return this.View(model);
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = $"Failed to load lists: {ex.Message}";
            return this.View(new PagedResult<TodoListWebApiModel>(Array.Empty<TodoListWebApiModel>(), 0, page, pageSize));
        }
    }

    [HttpGet]
    public IActionResult Create()
    {
        return this.View(new TodoListCreateVm());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TodoListCreateVm vm, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(vm);
        if (!this.ModelState.IsValid)
        {
            return this.View(vm);
        }

        try
        {
            var created = await this.api.CreateAsync(vm.Title, vm.Description, ct);
            this.TempData["Ok"] = "List created.";
            return this.RedirectToAction(nameof(this.Edit), new { id = created.id });
        }
        catch (HttpRequestException ex)
        {
            this.ModelState.AddModelError(string.Empty, $"API rejected the create: {ex.Message}");
            return this.View(vm);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        try
        {
            var dto = await this.api.GetByIdAsync(id, ct);
            if (dto is null)
            {
                return this.NotFound();
            }

            var vm = new TodoListEditVm
            {
                Id = dto.id,
                Title = dto.title,
                Description = dto.description,
                CanManageShares = await this.api.CanManageSharesAsync(dto.id, ct),
            };

            return this.View(vm);
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = $"Cannot open list: {ex.Message}";
            return this.RedirectToAction(nameof(this.Index));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(TodoListEditVm vm, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(vm);
        if (!this.ModelState.IsValid)
        {
            return this.View(vm);
        }

        try
        {
            var ok = await this.api.UpdateAsync(vm.Id, vm.Title, vm.Description, ct);
            this.TempData[ok ? "Ok" : "Error"] = ok ? "List updated." : "List not found.";
            return this.RedirectToAction(nameof(this.Edit), new { id = vm.Id });
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "You’re a Viewer on this list and can’t modify it."
                : ex.Message;
            return this.RedirectToAction(nameof(this.Edit), new { id = vm.Id });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            var dto = await this.api.GetByIdAsync(id, ct);
            return dto is null ? this.NotFound() : this.View(dto);
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = $"Cannot load list for delete: {ex.Message}";
            return this.RedirectToAction(nameof(this.Index));
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken ct)
    {
        try
        {
            var ok = await this.api.DeleteAsync(id, ct);
            this.TempData["Ok"] = ok ? "List deleted." : "List not found.";
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = string.IsNullOrWhiteSpace(ex.Message)
                ? "Only the list owner can delete this list."
                : ex.Message;
        }

        return this.RedirectToAction(nameof(this.Index));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        try
        {
            var dto = await this.api.GetByIdAsync(id, ct);
            return dto is null ? this.NotFound() : this.View(dto);
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = $"Cannot load details: {ex.Message}";
            return this.RedirectToAction(nameof(this.Index));
        }
    }

    [HttpGet]
    public async Task<IActionResult> Tasks(int listId, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        if (listId <= 0)
        {
            return this.BadRequest("listId required.");
        }

        try
        {
            var model = await this.taskApi.GetByListPagedAsync(listId, page, pageSize, ct);

            var ids = model.Items.Select(x => x.AssigneeUserId);
            var emailMap = await this.directory.GetEmailsByIdsAsync(ids, ct);

            this.ViewBag.ListId = listId;
            this.ViewBag.AssigneeEmails = emailMap;
            return this.View(model);
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = $"You don’t have access to this list (or it was removed). Details: {ex.Message}";
            return this.RedirectToAction(nameof(this.Index));
        }
    }

    [HttpGet("/Tasks")]
    public IActionResult TasksAlias([FromQuery] int listId, int page = 1, int pageSize = 20)
    {
        return this.RedirectToAction(nameof(this.Tasks), new { listId, page, pageSize });
    }

    // ===================== SHARING (Owner only) =====================
    [HttpGet]
    public async Task<IActionResult> Shares(int listId, CancellationToken ct)
    {
        if (!await this.api.CanManageSharesAsync(listId, ct))
        {
            return this.Forbid();
        }

        var items = await this.shareApi.GetSharesAsync(listId, ct);
        return this.PartialView("_Shares", items);
    }

    // CHANGED: expect userEmail; pass it to service which posts { userEmail, role }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddShare(int listId, string userEmail, ShareRole role, CancellationToken ct)
    {
        if (!await this.api.CanManageSharesAsync(listId, ct))
        {
            this.TempData["Error"] = "Only the list owner can manage sharing.";
            return this.RedirectToAction(nameof(this.Edit), new { id = listId });
        }

        if (string.IsNullOrWhiteSpace(userEmail))
        {
            this.TempData["Error"] = "User email is required.";
            return this.RedirectToAction(nameof(this.Edit), new { id = listId });
        }

        try
        {
            _ = await this.shareApi.AddShareAsync(listId, userEmail.Trim(), role, ct);
            this.TempData["Ok"] = "Access granted.";
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = $"Failed to add share: {ex.Message}";
        }

        return this.RedirectToAction(nameof(this.Edit), new { id = listId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeShareRole(int listId, int shareId, ShareRole role, CancellationToken ct)
    {
        if (!await this.api.CanManageSharesAsync(listId, ct))
        {
            this.TempData["Error"] = "Only the list owner can manage sharing.";
            return this.RedirectToAction(nameof(this.Edit), new { id = listId });
        }

        try
        {
            var ok = await this.shareApi.UpdateShareRoleAsync(listId, shareId, role, ct);
            this.TempData[ok ? "Ok" : "Error"] = ok
                ? "Role updated."
                : "You are not allowed to change shares for this list.";
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = $"Failed to update share: {ex.Message}";
        }

        return this.RedirectToAction(nameof(this.Edit), new { id = listId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveShare(int listId, int shareId, CancellationToken ct)
    {
        if (!await this.api.CanManageSharesAsync(listId, ct))
        {
            this.TempData["Error"] = "Only the list owner can manage sharing.";
            return this.RedirectToAction(nameof(this.Edit), new { id = listId });
        }

        try
        {
            var ok = await this.shareApi.RemoveShareAsync(listId, shareId, ct);
            this.TempData[ok ? "Ok" : "Error"] = ok
                ? "Access removed."
                : "You are not allowed to remove shares for this list.";
        }
        catch (HttpRequestException ex)
        {
            this.TempData["Error"] = $"Failed to remove share: {ex.Message}";
        }

        return this.RedirectToAction(nameof(this.Edit), new { id = listId });
    }
}
