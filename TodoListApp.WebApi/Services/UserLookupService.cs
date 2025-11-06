using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Identity;

namespace TodoListApp.WebApi.Services
{
    public sealed class UserLookupService : IUserLookupService
    {
        private readonly UserManager<ApplicationUser> userManager;

        public UserLookupService(UserManager<ApplicationUser> userManager)
        {
            this.userManager = userManager;
        }

        public Task<ApplicationUser?> FindByIdAsync(string id, CancellationToken ct = default)
            => this.userManager.FindByIdAsync(id) !;

        public Task<ApplicationUser?> FindByEmailAsync(string email, CancellationToken ct = default)
            => this.userManager.FindByEmailAsync(email)!;

        public Task<ApplicationUser?> FindByUserNameAsync(string userName, CancellationToken ct = default)
            => this.userManager.FindByNameAsync(userName) !;

        public async Task<IReadOnlyList<(string Id, string UserName, string Email)>> SearchAsync(string query, CancellationToken ct = default)
        {
            query = (query ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(query))
            {
                return Array.Empty<(string, string, string)>();
            }

            var users = await this.userManager.Users.AsNoTracking()
                .Where(u =>
                    (u.Email != null && EF.Functions.Like(u.Email, $"%{query}%")) ||
                    (u.UserName != null && EF.Functions.Like(u.UserName, $"%{query}%")))
                .OrderBy(u => u.UserName)
                .Take(20)
                .Select(u => new { u.Id, u.UserName, u.Email })
                .ToListAsync(ct);

            return users.Select(u => (u.Id, u.UserName ?? string.Empty, u.Email ?? string.Empty)).ToList();
        }

        public Task<bool> ExistsByIdAsync(string id, CancellationToken ct = default)
            => this.userManager.Users.AsNoTracking().AnyAsync(u => u.Id == id, ct);

        // NEW METHODS ADDED FOR SHARING SYSTEM
        public async Task<string?> GetUserIdByEmailAsync(string email, CancellationToken ct = default)
        {
            var user = await this.userManager.FindByEmailAsync(email);
            return user?.Id;
        }

        public async Task<string?> GetUserEmailByIdAsync(string userId, CancellationToken ct = default)
        {
            var user = await this.userManager.FindByIdAsync(userId);
            return user?.Email;
        }

        public async Task<Dictionary<string, string>> GetUserEmailsByIdsAsync(IEnumerable<string> userIds, CancellationToken ct = default)
        {
            var distinctUserIds = userIds.Distinct().ToList();
            if (!distinctUserIds.Any())
            {
                return new Dictionary<string, string>();
            }

            var users = await this.userManager.Users
                .Where(u => distinctUserIds.Contains(u.Id))
                .Select(u => new { u.Id, u.Email })
                .ToListAsync(ct);

            return users.ToDictionary(u => u.Id, u => u.Email ?? string.Empty);
        }

        public async Task<Dictionary<string, string>> GetUserNamesByIdsAsync(IEnumerable<string> userIds, CancellationToken ct = default)
        {
            var distinctUserIds = userIds.Distinct().ToList();
            if (!distinctUserIds.Any())
            {
                return new Dictionary<string, string>();
            }

            var users = await this.userManager.Users
                .Where(u => distinctUserIds.Contains(u.Id))
                .Select(u => new { u.Id, u.UserName })
                .ToListAsync(ct);

            return users.ToDictionary(u => u.Id, u => u.UserName ?? string.Empty);
        }
    }
}
