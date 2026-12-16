using System.Reflection;
using MicroserviceSongControllerV5.Data;
using MicroserviceSongControllerV5.Interfaces;
using MicroserviceSongControllerV5.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Resolve the connection string from configuration (appsettings.json, User Secrets,
// or the ConnectionStrings__DefaultConnection environment variable). Credentials are
// never hardcoded in C# and are not logged by the application.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found. Configure it in appsettings.json, " +
        "User Secrets, or the ConnectionStrings__DefaultConnection environment variable.");

// Register EF Core with the SQL Server provider. SongDbContext maps the existing
// BDD_PoliMusic_Song / TBL_SONG schema; no migrations or database creation are used.
builder.Services.AddDbContext<SongDbContext>(options =>
    options.UseSqlServer(connectionString));

// Service layer registration. Scoped lifetime matches the per-request DbContext.
builder.Services.AddScoped<ISongService, SongService>();

// Controllers are used instead of Minimal APIs; ApiController enables automatic model validation.
builder.Services.AddControllers();

// ProblemDetails standardizes error responses without exposing exception or database details.
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "MicroserviceSongControllerV5 API",
        Version = "v1",
        Description = "RESTful CRUD API for the PoliMusic song catalog stored in SQL Server table dbo.TBL_SONG."
    });

    // Include XML documentation from controllers and DTOs in Swagger summaries/schemas.
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

// Centralized exception handling: log the exception server-side and return a generic 500.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MicroserviceSongControllerV5 API v1");
        options.DocumentTitle = "MicroserviceSongControllerV5 API";
        options.DisplayRequestDuration();
    });
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
