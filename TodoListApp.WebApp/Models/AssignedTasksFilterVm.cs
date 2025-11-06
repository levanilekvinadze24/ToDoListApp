namespace TodoListApp.WebApp.Models
{
    public sealed class AssignedTasksFilterVm
    {
        public string? AssigneeUserId { get; set; }

        public bool? IsCompleted { get; set; }

        public DateTime? DueBefore { get; set; }

        public DateTime? DueAfter { get; set; }

        // dueUtc | title | createdUtc
        public string SortBy { get; set; } = "dueUtc";

        public bool Desc { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        // არასოდეს იყოს null — ცარიელი default შედეგი
        public TaskPagedResult Result { get; set; } =
            new (Array.Empty<TaskWebApiModel>(), 0, 1, 20);

        // --- Helpers UI-სთვის ---
        public int LastPage
            => (int)Math.Ceiling((double)(this.Result?.total ?? 0) / Math.Max(1, this.PageSize));

        public bool HasPrev => this.Page > 1;

        public bool HasNext => this.Page < Math.Max(1, this.LastPage);

        public int PrevPage => Math.Max(1, this.Page - 1);

        public int NextPage => Math.Min(Math.Max(1, this.LastPage), this.Page + 1);

        // NEW: ფორმიდან მოვდივართ თუ არა (რათა ნაგულისხმევი Active მხოლოდ პირველ გახსნაზე იმუშაოს)
        public bool FromFilter { get; set; }

        // NEW: მხოლოდ ვადაგასული აქტიური ტასკები
        public bool OnlyOverdue { get; set; }

        // Redirect/Link route values ერთ ხაზად
        public object ToRouteValues() => new
        {
            assigneeUserId = this.AssigneeUserId,
            isCompleted = this.IsCompleted,
            dueBefore = this.DueBefore?.ToString("o"),
            dueAfter = this.DueAfter?.ToString("o"),
            sortBy = this.SortBy,
            desc = this.Desc,
            page = this.Page,
            pageSize = this.PageSize,
            onlyOverdue = this.OnlyOverdue, // NEW
            fromFilter = this.FromFilter,   // NEW
        };
    }
}
