// PATH: TodoListApp.WebApi/Services/Interfaces/UsersController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApi.Services;

namespace TodoListApp.WebApi.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/users")]
    public sealed class UsersController : ControllerBase
    {
        private readonly IUserLookupService lookup;

        public UsersController(IUserLookupService lookup)
        {
            this.lookup = lookup;
        }

        // GET /api/users/lookup?query=demo@todo.local
        [HttpGet("lookup")]
        public async Task<ActionResult<IEnumerable<UserLookupDto>>> Lookup([FromQuery] string query, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return this.BadRequest("query is required");
            }

            var hits = await this.lookup.SearchAsync(query.Trim(), ct);
            return this.Ok(hits.Select(h => new UserLookupDto(h.Id, h.UserName, h.Email)));
        }

        // GET /api/users/emails?ids=id1,id2,id3
        [HttpGet("emails")]
        public async Task<ActionResult<Dictionary<string, string>>> GetEmailsByIds([FromQuery] string? ids, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(ids))
            {
                return this.Ok(new Dictionary<string, string>());
            }

            var list = ids
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (list.Length == 0)
            {
                return this.Ok(new Dictionary<string, string>());
            }

            var map = await this.lookup.GetUserEmailsByIdsAsync(list, ct);
            return this.Ok(map);
        }
    }

    public sealed record UserLookupDto(string id, string userName, string email);
}
