using System.Reflection;
using MicroserviceSongV5.Data;
using MicroserviceSongV5.Endpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// The connection string comes from configuration (appsettings.json, user secrets,
// or the ConnectionStrings__DefaultConnection environment variable). It is never
// hardcoded in source code and is not written to logs by this application.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found. Configure it in appsettings.json, " +
        "user secrets, or the ConnectionStrings__DefaultConnection environment variable.");

// Register EF Core with SQL Server. The existing database schema is mapped as-is;
// no migrations or database-creation calls are made by the application.
builder.Services.AddDbContext<SongDbContext>(options =>
    options.UseSqlServer(connectionString));

// ProblemDetails gives API consumers consistent JSON errors without exposing
// exception details or database internals.
builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "MicroserviceSongV5 API",
        Version = "v1",
        Description = "RESTful CRUD API for the PoliMusic catalog stored in the SQL Server table dbo.TBL_SONG."
    });

    // Include XML documentation for models and endpoint descriptions in Swagger.
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

// Centralized exception handling. The exception is logged server-side and the
// client receives a generic 500 ProblemDetails response.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MicroserviceSongV5 API v1");
        options.DocumentTitle = "MicroserviceSongV5 API";
        options.DisplayRequestDuration();
    });
}

app.UseHttpsRedirection();

app.MapSongEndpoints();

app.Run();
