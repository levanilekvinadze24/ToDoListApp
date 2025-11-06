namespace TodoListApp.WebApi.Models.TodoLists
{
    public sealed class CreateTodoListRequest
    {
        public string Title { get; init; } = null!;

        public string? Description { get; init; }
    }
}
