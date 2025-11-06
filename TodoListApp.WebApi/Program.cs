// PATH: TodoListApp.WebApi/Program.cs
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using TodoListApp.Services.Database.Data;          // TodoListDbContext
using TodoListApp.WebApi.Identity;                 // ApplicationUser, UsersDbContext
using TodoListApp.WebApi.Services;                 // IUserLookupService, UserLookupService, ITokenService, TokenService, ITodoListAccessService
using DbServices = TodoListApp.Services.Database.Services;

var builder = WebApplication.CreateBuilder(args);
var env = builder.Environment; // <— use environment guard

// ---------- DBs ----------
builder.Services.AddDbContext<TodoListDbContext>(opt =>
{
    _ = opt.UseSqlServer(builder.Configuration.GetConnectionString("TodoListDb"));

    // opt.EnableSensitiveDataLogging(); // ❌ REMOVE to avoid EF warning; uncomment ONLY when debugging locally
    _ = opt.EnableDetailedErrors();          // fine to keep on in Dev; harmless in Prod
});

builder.Services.AddDbContext<UsersDbContext>(opt =>
{
    _ = opt.UseSqlServer(builder.Configuration.GetConnectionString("UsersDb"));

    // No sensitive logging here either
});

// Optional but recommended so Identity token providers have DP
builder.Services.AddDataProtection();

// ---------- Identity ----------
builder.Services
    .AddIdentityCore<ApplicationUser>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.Password.RequiredLength = 6;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.SignIn.RequireConfirmedEmail = false; // dev
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<UsersDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.Configure<DataProtectionTokenProviderOptions>(o =>
{
    o.TokenLifespan = TimeSpan.FromHours(2);
});

// ---------- JWT ----------
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection.GetValue<string>("Key") ?? throw new InvalidOperationException("Missing config: Jwt:Key");
var jwtIssuer = jwtSection.GetValue<string>("Issuer") ?? throw new InvalidOperationException("Missing config: Jwt:Issuer");
var jwtAudience = jwtSection.GetValue<string>("Audience") ?? throw new InvalidOperationException("Missing config: Jwt:Audience");
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));

builder.Services
    .AddAuthentication(o =>
    {
        o.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        o.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.FromMinutes(2),
        };
    });

// ---------- AuthZ (fallback require auth) ----------
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .Build();
});

// ---------- CORS ----------
builder.Services.AddCors(opt =>
{
    opt.AddPolicy("AllowWebApp", p => p
        .WithOrigins("https://localhost:7299", "http://localhost:5041")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// ---------- App services ----------
builder.Services.AddScoped<DbServices.ITodoListDatabaseService, DbServices.TodoListDatabaseService>();
builder.Services.AddScoped<DbServices.ITaskDatabaseService, DbServices.TaskDatabaseService>();
builder.Services.AddScoped<IUserLookupService, UserLookupService>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<ITodoListAccessService, TodoListAccessService>();

// Controllers + JSON config (ENUMS AS STRINGS!)
builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
    {
        // Allows sending/receiving "Editor"/"Viewer" for ShareRole
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();

// ---------- Swagger + JWT ----------
builder.Services.AddSwaggerGen(c =>
{
    // UNIQUE SCHEMA IDS (fixes TaskDto collisions)
    c.CustomSchemaIds(type =>
    {
        // Non-generic: use full name, normalized
        if (!type.IsGenericType)
        {
            return (type.FullName ?? type.Name).Replace('+', '_').Replace('.', '_');
        }

        // Generic types: Namespace_TypeName_GenericArg1_GenericArg2...
        var genericArgs = string.Join(
            "_",
            type.GetGenericArguments()
                .Select(t => (t.FullName ?? t.Name).Replace('+', '_').Replace('.', '_')));

        var name = type.Name;
        var tick = name.IndexOf('`');
        if (tick >= 0)
        {
            name = name[..tick];
        }

        var ns = (type.Namespace ?? "Global").Replace('.', '_');
        return $"{ns}_{name}_{genericArgs}";
    });

    c.SwaggerDoc("v1", new OpenApiInfo { Title = "TodoList API", Version = "v1" });

    var jwtScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Put **ONLY** your JWT Bearer token here",
    };

    c.AddSecurityDefinition("Bearer", jwtScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { { jwtScheme, Array.Empty<string>() }, });
});

var app = builder.Build();

// ---- PRINT WHICH DB & AUTO-MIGRATE (dev-safe) ----
if (env.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    // TodoListDb
    var todoDb = scope.ServiceProvider.GetRequiredService<TodoListDbContext>();
    var cnn = todoDb.Database.GetDbConnection();
    Console.WriteLine($"[TodoListDb] -> {cnn.DataSource} / {cnn.Database}");
    try
    {
        todoDb.Database.Migrate();
        Console.WriteLine("[TodoListDb] migrations applied.");
    }
    catch (Exception ex)
    {
        Console.WriteLine("!!! TodoListDb migrate failed: " + ex);
        throw;
    }

    // UsersDb (Identity) – optional but nice in dev
    try
    {
        var usersDb = scope.ServiceProvider.GetRequiredService<UsersDbContext>();
        usersDb.Database.Migrate();
    }
    catch (Exception ex)
    {
        Console.WriteLine("!!! UsersDb migrate failed: " + ex);
        throw;
    }
}

if (env.IsDevelopment())
{
    _ = app.UseSwagger();
    _ = app.UseSwaggerUI();

    // DEV SEED: demo user (demo@todo.local / Demo123!)
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();

    var email = "demo@todo.local";
    var user = await userMgr.FindByEmailAsync(email);
    if (user is null)
    {
        user = new ApplicationUser { UserName = "demo", Email = email, EmailConfirmed = true };
        _ = await userMgr.CreateAsync(user, "Demo123!");
    }
}

app.UseHttpsRedirection();
app.UseCors("AllowWebApp");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
