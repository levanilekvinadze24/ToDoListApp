namespace TodoListApp.WebApi.Dtos.TodoLists
{
    public sealed class TodoListUpdateDto
    {
        public string Title { get; set; } = default!;

        public string? Description { get; set; }
    }
}
