namespace TodoListApp.WebApi.Models.Comments;

public sealed class CommentDto
{
    public int Id { get; set; }

    public string Text { get; set; } = string.Empty;

    public string AuthorUserId { get; set; } = string.Empty;

    public DateTime CreatedUtc { get; set; }

    public DateTime? UpdatedUtc { get; set; }
}
