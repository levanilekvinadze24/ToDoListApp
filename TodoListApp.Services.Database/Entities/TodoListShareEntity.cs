using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TodoListApp.Services.Database.Entities;

public sealed class TodoListShareEntity
{
    public int Id { get; set; }

    [ForeignKey(nameof(TodoList))]
    public int TodoListId { get; set; }

    [MaxLength(450)]
    public string UserId { get; set; } = null!;

    public TodoListShareRole Role { get; set; }

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public TodoListEntity TodoList { get; set; } = null!;
}
