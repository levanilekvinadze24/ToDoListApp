namespace TodoListApp.WebApi.Models.Comments;

public sealed record AddCommentRequest(string text);
public sealed record UpdateCommentRequest(string text);
