namespace TodoListApp.WebApi.Models.TodoLists
{
    public sealed class TodoListDto
    {
        public int Id { get; init; }

        public string Title { get; init; } = null!;

        public string? Description { get; init; }

        public DateTime CreatedUtc { get; set; }
    }
}
