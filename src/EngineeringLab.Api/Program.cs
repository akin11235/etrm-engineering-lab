using System.Text.Json.Serialization;
using EngineeringLab.Api.Sender;
using EngineeringLab.Api.Settlement;
using EngineeringLab.Application.Settlement;
using EngineeringLab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddSettlementApplication();
builder.Services.AddLabPersistence();
builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.Converters.Add(new DecimalStringConverter());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// On a developer machine the app builds its own tables, so "docker compose up" and "dotnet run" are enough.
if (app.Configuration.GetValue("Database:MigrateOnStart", false))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<LabDbContext>().Database.MigrateAsync();
}

app.UseDefaultFiles();
// The page changes as the lesson is built. "no-cache" makes the browser check for a newer copy every time (it is cheap: an ETag).
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache",
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .WithName("Health");
app.MapSettlementEndpoints();
app.MapSenderEndpoints();

app.Run();

// Lets the integration tests start the app in memory (WebApplicationFactory<Program>).
public partial class Program;
