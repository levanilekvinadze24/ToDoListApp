using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Models;
using TodoListApp.WebApp.Services.WebApi;

namespace TodoListApp.WebApp.Controllers
{
    [Authorize]
    public sealed class TagController : Controller
    {
        private readonly ITaskWebApiService api;

        public TagController(ITaskWebApiService api)
        {
            this.api = api;
        }

        // US18
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var vm = new TagListVm { Items = await this.api.GetAllTagsAsync(ct) };
            return this.View(vm);
        }

        // US19
        [HttpGet]
        public async Task<IActionResult> Tasks(int tagId, int page = 1, int pageSize = 10, CancellationToken ct = default)
        {
            var tags = await this.api.GetAllTagsAsync(ct);
            var tag = tags.FirstOrDefault(t => t.Id == tagId);
            if (tag is null)
            {
                this.TempData["Error"] = "Tag not found.";
                return this.RedirectToAction(nameof(this.Index));
            }

            var result = await this.api.GetTasksByTagPagedAsync(tagId, page, pageSize, ct);

            var vm = new TaggedTasksVm
            {
                TagId = tagId,
                TagName = tag.Name,
                Result = result,
                Page = page,
                PageSize = pageSize,
            };
            return this.View(vm);
        }

        // US20
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int taskId, string tagName, CancellationToken ct)
        {
            if (!string.IsNullOrWhiteSpace(tagName))
            {
                await this.api.AddTagAsync(taskId, tagName, ct);
            }

            this.TempData["Ok"] = "Tag added.";
            return this.RedirectToAction("Edit", "Task", new { id = taskId });
        }

        // US21
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int taskId, int tagId, CancellationToken ct)
        {
            await this.api.RemoveTagAsync(taskId, tagId, ct);
            this.TempData["Ok"] = "Tag removed.";
            return this.RedirectToAction("Edit", "Task", new { id = taskId });
        }
    }
}
