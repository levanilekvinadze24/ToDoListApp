namespace TodoListApp.WebApi.Models.Tags
{
    public sealed class TagDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int UsageCount
        {
            get; set;
        }// for /api/tags (all)
    }
}
