namespace TodoListApp.WebApi.Models.Auth;

public sealed record LoginRequest(string userNameOrEmail, string password);
