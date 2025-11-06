// PATH: TodoListApp.WebApi/Services/Interfaces/ITaskDatabaseService.cs
using TodoListApp.WebApi.Dtos;

namespace TodoListApp.WebApi.Services.Interfaces
{
    public interface ITaskDatabaseService
    {
        Task<TaskDto?> GetByIdAsync(int id, CancellationToken ct = default);

        // სხვა მეთოდები (CRUD, paging) თუ გაქვს, დატოვე უცვლელად.
    }
}
