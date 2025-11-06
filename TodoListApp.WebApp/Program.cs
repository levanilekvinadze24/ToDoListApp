using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication.Cookies;
using TodoListApp.WebApp.Services;
using CoreServices = TodoListApp.WebApp.Services;              // ITodoListWebApiService/TodoListWebApiService
using WebApiServices = TodoListApp.WebApp.Services.WebApi;     // ITaskWebApiService/TaskWebApiService

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// IHttpContextAccessor (JWT ქუქიდან)
builder.Services.AddHttpContextAccessor();

// Cookie auth (UI)
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.LogoutPath = "/Account/Logout";
        o.AccessDeniedPath = "/Account/Login";
        o.Cookie.Name = "WebApp.Auth";
        o.SlidingExpiration = true;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// DelegatingHandler — JWT cookie → Authorization header
builder.Services.AddTransient<AuthDelegatingHandler>();

// ---------- HttpClient common config ----------
static void ConfigureApiClient(HttpClient client, IConfiguration cfg)
{
    var baseUrl = cfg["ApiBaseUrl"];
    if (string.IsNullOrWhiteSpace(baseUrl))
    {
        throw new InvalidOperationException("ApiBaseUrl is missing. Set it in appsettings.json.");
    }

    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/", UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(cfg.GetValue<int?>("HttpClient:TimeoutSeconds") ?? 30);
    client.DefaultRequestHeaders.Accept.Clear();
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
}

// --------- API clients ---------

// Auth API (login/register)
builder.Services
    .AddHttpClient<IAuthWebApiService, CoreServices.AuthWebApiService>()
    .ConfigureHttpClient((sp, client) => ConfigureApiClient(client, sp.GetRequiredService<IConfiguration>()));

// TodoList API client + JWT
builder.Services
    .AddHttpClient<ITodoListWebApiService, CoreServices.TodoListWebApiService>()
    .ConfigureHttpClient((sp, client) => ConfigureApiClient(client, sp.GetRequiredService<IConfiguration>()))
    .AddHttpMessageHandler<AuthDelegatingHandler>();

// Task API client + JWT
builder.Services
    .AddHttpClient<WebApiServices.ITaskWebApiService, WebApiServices.TaskWebApiService>()
    .ConfigureHttpClient((sp, client) => ConfigureApiClient(client, sp.GetRequiredService<IConfiguration>()))
    .AddHttpMessageHandler<AuthDelegatingHandler>();

// Share API client + JWT
builder.Services
    .AddHttpClient<WebApiServices.IShareWebApiService, WebApiServices.ShareWebApiService>()
    .ConfigureHttpClient((sp, client) => ConfigureApiClient(client, sp.GetRequiredService<IConfiguration>()))
    .AddHttpMessageHandler<AuthDelegatingHandler>();

// NEW: User directory API client + JWT
builder.Services
    .AddHttpClient<IUserDirectoryWebApiService, UserDirectoryWebApiService>()
    .ConfigureHttpClient((sp, client) => ConfigureApiClient(client, sp.GetRequiredService<IConfiguration>()))
    .AddHttpMessageHandler<AuthDelegatingHandler>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    _ = app.UseExceptionHandler("/Home/Error");
    _ = app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=TodoList}/{action=Index}/{id?}");

app.Run();
