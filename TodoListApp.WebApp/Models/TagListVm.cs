namespace TodoListApp.WebApp.Models
{

    public sealed class TagListVm
    {
        public IEnumerable<TagWebApiModel> Items { get; set; } = Array.Empty<TagWebApiModel>();
    }
}
