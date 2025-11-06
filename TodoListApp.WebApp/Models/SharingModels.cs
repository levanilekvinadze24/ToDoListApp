namespace TodoListApp.WebApp.Models;

public enum ShareRole
{
    Viewer = 0,
    Editor = 1,
}

public sealed record ShareDto(
    int id,
    int todoListId,
    string userId,
    string? userName,
    string? email,
    ShareRole role,
    DateTime createdUtc);

public sealed record AddShareRequest(string userIdOrEmail, ShareRole role);
public sealed record UpdateShareRoleRequest(ShareRole role);
