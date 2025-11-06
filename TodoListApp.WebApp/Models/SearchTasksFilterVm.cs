namespace TodoListApp.WebApp.Models
{
    public class SearchTasksFilterVm
    {
        public string? Title { get; set; }

        public DateTime? CreatedAfter { get; set; }

        public DateTime? CreatedBefore { get; set; }

        public DateTime? DueAfter { get; set; }

        public DateTime? DueBefore { get; set; }

        public string? AssigneeUserId { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public TaskPagedResult Result { get; set; } = new TaskPagedResult(
            new List<TaskWebApiModel>(),
            0,
            1,
            10);

        public bool HasFilters => !string.IsNullOrEmpty(this.Title) || this.CreatedAfter.HasValue ||
                                 this.CreatedBefore.HasValue || this.DueAfter.HasValue ||
                                 this.DueBefore.HasValue || !string.IsNullOrEmpty(this.AssigneeUserId);
    }
}
