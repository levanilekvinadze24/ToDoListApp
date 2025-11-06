namespace TodoListApp.Services.Database.Entities
{
    public sealed class TagEntity
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public ICollection<TaskTagEntity> TaskTags { get; set; } = new List<TaskTagEntity>();
    }
}
