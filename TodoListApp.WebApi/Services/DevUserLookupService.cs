// PATH: TodoListApp.WebApi/Services/DevUserLookupService.cs
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Identity;

namespace TodoListApp.WebApi.Services
{
    /// <summary>Dev-friendly lookup that queries Identity via UserManager.</summary>
    public sealed class DevUserLookupService : IUserLookupService
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public DevUserLookupService(UserManager<ApplicationUser> userManager)
        {
            this._userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
        }

        public Task<ApplicationUser?> FindByIdAsync(string id, CancellationToken ct = default)
            => this._userManager.FindByIdAsync(id)!;

        public Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken ct = default)
            => this._userManager.FindByEmailAsync(email)!;

        public Task<ApplicationUser?> FindByUserNameAsync(string userName, CancellationToken ct = default)
            => this._userManager.FindByNameAsync(userName)!;

        public async Task<IReadOnlyList<(string Id, string UserName, string Email)>> SearchAsync(string query, CancellationToken ct = default)
        {
            query = (query ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(query))
            {
                return Array.Empty<(string, string, string)>();
            }

            var hits = await this._userManager.Users.AsNoTracking()
                .Where(u =>
                    (u.Email != null && EF.Functions.Like(u.Email, $"%{query}%")) ||
                    (u.UserName != null && EF.Functions.Like(u.UserName, $"%{query}%")))
                .OrderBy(u => u.UserName)
                .Take(20)
                .Select(u => new { u.Id, u.UserName, u.Email })
                .ToListAsync(ct);

            return hits.Select(u => (u.Id, u.UserName ?? string.Empty, u.Email ?? string.Empty)).ToList();
        }

        public Task<bool> ExistsByIdAsync(string id, CancellationToken ct = default)
            => this._userManager.Users.AsNoTracking().AnyAsync(u => u.Id == id, ct);

        // ===== NEW: implement interface convenience methods =====
        public async Task<string?> GetUserIdByEmailAsync(string email, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(email)) { return null; }
            var user = await this._userManager.FindByEmailAsync(email);
            return user?.Id;
        }

        public async Task<string?> GetUserEmailByIdAsync(string userId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return null;
            }

            return await this._userManager.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.Email)
                .FirstOrDefaultAsync(ct);
        }

        public async Task<Dictionary<string, string>> GetUserEmailsByIdsAsync(IEnumerable<string> userIds, CancellationToken ct = default)
        {
            var ids = userIds?.Where(s => !string.IsNullOrWhiteSpace(s))
                              .Distinct(StringComparer.Ordinal)
                              .ToArray() ?? Array.Empty<string>();
            if (ids.Length == 0)
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            var rows = await this._userManager.Users.AsNoTracking()
                .Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.Email })
                .ToListAsync(ct);

            var dict = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var r in rows)
            {
                dict[r.Id] = r.Email ?? string.Empty;
            }

            return dict;
        }
    }
}
