namespace TodoListApp.Services.Database.Extensions;
public static class QueryableExtensions
{
    public static IQueryable<T> Page<T>(this IQueryable<T> source, int page, int pageSize)
        => source.Skip((page - 1) * pageSize).Take(pageSize);
}
