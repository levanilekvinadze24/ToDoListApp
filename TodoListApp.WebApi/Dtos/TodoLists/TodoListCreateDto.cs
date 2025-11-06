namespace TodoListApp.WebApi.Dtos.TodoLists
{
    public sealed class TodoListCreateDto
    {
        public string Title { get; set; } = default!;

        public string? Description { get; set; }
    }
}
