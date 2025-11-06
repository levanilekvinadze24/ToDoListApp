namespace TodoListApp.WebApp.Models
{
    public sealed class TagWebApiModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int UsageCount { get; set; }
    }
}
