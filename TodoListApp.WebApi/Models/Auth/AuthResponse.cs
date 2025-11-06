namespace TodoListApp.WebApi.Models.Auth;

public sealed record AuthResponse(
    string accessToken,
    DateTime expiresUtc,
    string userId,
    string userName,
    string? email);
