using System.ComponentModel.DataAnnotations;

namespace TodoListApp.WebApp.Models;

// === MVC ViewModels for TodoLists ===
public sealed class TodoListCreateVm
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }
}

public sealed class TodoListEditVm
{
    [Required]
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool CanManageShares { get; set; }
}
