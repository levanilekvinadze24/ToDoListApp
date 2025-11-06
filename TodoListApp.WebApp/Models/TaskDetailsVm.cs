namespace TodoListApp.WebApp.Models
{
    public sealed class TaskDetailsVm
    {
        public int Id { get; set; }

        public int TodoListId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool IsCompleted { get; set; }

        public DateTime? DueUtc { get; set; }

        public string? AssigneeUserId { get; set; }

        // NEW: tags shown on Details page (US17)
        public IEnumerable<TagWebApiModel> Tags { get; set; } = Array.Empty<TagWebApiModel>();

        public IEnumerable<CommentWebApiModel> Comments { get; set; } = Array.Empty<CommentWebApiModel>();

        public string? NewTagName { get; set; }

        public bool IsOverdueUtc(DateTime nowUtc) =>
            this.DueUtc.HasValue && !this.IsCompleted && this.DueUtc.Value < nowUtc;
    }
}
