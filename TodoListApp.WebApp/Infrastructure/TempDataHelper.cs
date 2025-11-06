// PATH: TodoListApp.WebApp/Infrastructure/TempDataHelper.cs
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

public static class TempDataHelper
{
    public static void SetError(HttpContext? httpContext, string msg)
    {
        if (httpContext is null) { return; }

        var factory = httpContext.RequestServices.GetRequiredService<ITempDataDictionaryFactory>();
        var temp = factory.GetTempData(httpContext);
        temp["Error"] = msg;
    }
}
