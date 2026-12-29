using System.Text.Json.Serialization;
using CmdScale.EntityFrameworkCore.TimescaleDB;
using DryboxServer.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, AppJsonSerializerContext.Default);
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
string? connectionString = builder.Configuration.GetConnectionString("Timescale");

builder.Services.AddDbContext<DryboxContext>(options =>
    options.UseNpgsql(connectionString).UseTimescaleDb());

var app = builder.Build();

// Apply pending EF Core migrations before the app starts serving requests.
// Set Database__MigrateOnStartup=false to disable (e.g. if you run migrations separately).
if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    using IServiceScope scope = app.Services.CreateScope();
    DryboxContext db = scope.ServiceProvider.GetRequiredService<DryboxContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseWebAssemblyDebugging();
}

app.UseBlazorFrameworkFiles();
app.UseRouting();
app.MapStaticAssets();

RouteGroupBuilder api = app.MapGroup("api");

RouteGroupBuilder devices = api.MapGroup("devices");

devices.MapPost("/{deviceGuid}", async Task<Results<Ok, NotFound>> (Guid deviceGuid, [FromBody] IEnumerable<ReadingDto> readingDtos, DryboxContext context) =>
{
    DateTimeOffset now = DateTimeOffset.UtcNow;
    
    if (!await context.Devices.AnyAsync(d => d.Id == deviceGuid))
    {
        return TypedResults.NotFound();
    }

    IEnumerable<Reading> readings = readingDtos.Select(r => new Reading
    {
        DeviceId = deviceGuid,
        Timestamp = now.Subtract(TimeSpan.FromSeconds(r.Age)),
        Temperature = r.Temperature,
        Humidity = r.Humidity,
        BatteryVoltage = r.BatteryVoltage
    });
    
    await context.Readings.AddRangeAsync(readings);
    await context.SaveChangesAsync();

    return TypedResults.Ok();
}).WithName("AddReadings");

app.MapFallbackToFile("index.html");

app.Run();

public record ReadingDto(long Age, decimal Temperature, decimal Humidity, decimal BatteryVoltage);

[JsonSerializable(typeof(Reading[]))]
internal partial class AppJsonSerializerContext : JsonSerializerContext
{
}