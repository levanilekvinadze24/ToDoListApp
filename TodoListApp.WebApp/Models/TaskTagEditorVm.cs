namespace TodoListApp.WebApp.Models
{

    public sealed class TaskTagEditorVm
    {
        public int TaskId { get; set; }

        public IEnumerable<TagWebApiModel> Tags { get; set; } = Array.Empty<TagWebApiModel>();
    }
}
