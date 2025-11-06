namespace TodoListApp.WebApi.Dtos.Tasks
{
    public sealed class TaskCreateDto
    {
        public string Title { get; set; } = default!;

        public string? Description { get; set; }

        public DateTime? DueUtc { get; set; }
    }
}
