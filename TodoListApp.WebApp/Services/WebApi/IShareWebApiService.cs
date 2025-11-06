using TodoListApp.WebApp.Models;

namespace TodoListApp.WebApp.Services.WebApi;

public interface IShareWebApiService
{
    Task<IReadOnlyList<ShareDto>> GetSharesAsync(int listId, CancellationToken ct);

    Task<ShareDto> AddShareAsync(int listId, string userIdOrEmail, ShareRole role, CancellationToken ct);

    Task<bool> UpdateShareRoleAsync(int listId, int shareId, ShareRole role, CancellationToken ct);

    Task<bool> RemoveShareAsync(int listId, int shareId, CancellationToken ct);
}
