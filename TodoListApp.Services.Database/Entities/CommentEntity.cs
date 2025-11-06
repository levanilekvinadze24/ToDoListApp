using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TodoListApp.Services.Database.Entities;

public sealed class CommentEntity
{
    public int Id { get; set; }

    [ForeignKey(nameof(Task))]
    public int TaskId { get; set; }

    public TaskEntity Task { get; set; } = null!;

    [Required, MaxLength(2000)]
    public string Text { get; set; } = string.Empty;

    // Identity user id (nvarchar(450))
    [MaxLength(450)]
    public string AuthorUserId { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedUtc { get; set; }
}
