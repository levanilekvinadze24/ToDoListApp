using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TodoListApp.Services.Database.Entities;

// ინდექსები Assigned/Status/Due ფილტრებისთვის
[Index(nameof(AssigneeUserId))]
[Index(nameof(IsCompleted))]
[Index(nameof(DueUtc))]
public sealed class TaskEntity
{
    public int Id { get; set; }

    // FK to TodoList
    [ForeignKey(nameof(TodoList))]
    public int TodoListId { get; set; }

    public TodoListEntity? TodoList { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = null!;

    [MaxLength(2000)]
    public string? Description { get; set; }

    public DateTime? DueUtc { get; set; }

    public bool IsCompleted { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    // ვისზეა მინიჭებული (Identity user id, ჩვეულებრივ nvarchar(450))
    [MaxLength(450)]
    public string? AssigneeUserId { get; set; }

    // NEW: M:N navigation to tags
    public ICollection<TaskTagEntity> TaskTags { get; set; } = new List<TaskTagEntity>();

    public ICollection<CommentEntity> Comments { get; set; } = new List<CommentEntity>();

    // UI-სთვის გამოთვლითი ველი
    [NotMapped]
    public bool IsOverdue => !this.IsCompleted && this.DueUtc is DateTime d && d < DateTime.UtcNow;
}
