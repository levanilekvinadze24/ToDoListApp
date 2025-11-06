namespace TodoListApp.WebApi.Models.TodoLists.Tasks;

public enum TaskSortBy
{
    DueUtc = 0,
    CreatedUtc = 1, // თუ გაქვს CreatedUtc, ან ამოიღე
    Title = 2,
}

public sealed record AssignedTasksQuery(
    string assigneeId,
    bool? isCompleted = null,
    DateTime? dueBefore = null,
    DateTime? dueAfter = null,
    TaskSortBy sortBy = TaskSortBy.DueUtc,
    bool desc = false,
    int page = 1,
    int pageSize = 20);
