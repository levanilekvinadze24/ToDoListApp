// PATH: TodoListApp.WebApi/Controllers/SharesController.cs
using Microsoft.AspNetCore.Mvc;

namespace TodoListApp.WebApi.Controllers
{
    // Legacy placeholder to avoid routing conflicts with TodoListSharesController.
    // No endpoints are exposed; Swagger ignores it.
    [ApiController]
    [ApiExplorerSettings(IgnoreApi = true)]
    [Route("api/legacy/shares")]
    internal sealed class SharesController : ControllerBase
    {
        // Intentionally empty. Migrate all share endpoints to
        // TodoListSharesController under /api/todolists/{listId:int}/shares.
    }
}
