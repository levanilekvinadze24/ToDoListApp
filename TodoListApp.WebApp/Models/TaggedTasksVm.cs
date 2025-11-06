namespace TodoListApp.WebApp.Models
{

    public sealed class TaggedTasksVm
    {
        public int TagId { get; set; }

        public string TagName { get; set; } = string.Empty;

        public TaskPagedResult Result { get; set; } = new (Array.Empty<TaskWebApiModel>(), 0, 1, 10);

        public int Page { get; set; }

        public int PageSize { get; set; }
    }
}
