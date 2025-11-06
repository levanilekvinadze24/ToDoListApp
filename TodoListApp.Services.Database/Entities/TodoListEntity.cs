using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TodoListApp.Services.Database.Entities;

public sealed class TodoListEntity
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = null!;

    [MaxLength(2000)]
    public string? Description { get; set; }

    // NEW: when the list was created (used by your controller/DTO)
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    // Owner (Identity user id, nvarchar(450)); optional to keep old create paths working
    [MaxLength(450)]
    public string? OwnerUserId { get; set; }

    // Navigation
    public ICollection<TodoListShareEntity> Shares { get; set; } = new List<TodoListShareEntity>();

    public ICollection<TaskEntity> Tasks { get; set; } = new List<TaskEntity>();
}
