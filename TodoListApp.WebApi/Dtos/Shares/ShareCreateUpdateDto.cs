using TodoListApp.Services.Database.Entities;

namespace TodoListApp.WebApi.Dtos.Shares
{
    public sealed class ShareCreateUpdateDto
    {
        public string UserId { get; set; } = default!;

        public TodoListShareRole Role { get; set; }
    }
}
