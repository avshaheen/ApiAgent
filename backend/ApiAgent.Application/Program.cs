using System.Text.Json.Serialization;
using ApiAgent.Application.Extensions;
using ApiAgent.Application.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ---- Register services (see Extensions/IServiceCollectionExtensions.cs) ----
builder.Services.AddConfigs(builder.Configuration);
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddAppServices();
builder.Services.AddTools();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

// ---- HTTP pipeline ----
app.UseMiddleware<ErrorHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // http://localhost:5110/openapi/v1.json
}

app.MapControllers();

// ---- Create/update the database, then start ----
await app.ApplyMigrationsAsync();
await app.RunAsync();
