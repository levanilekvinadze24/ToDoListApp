namespace TodoListApp.WebApi.Models.TodoLists
{
    public sealed class UpdateTodoListRequest
    {
        public string Title { get; init; } = null!;

        public string? Description { get; init; }
    }
}
