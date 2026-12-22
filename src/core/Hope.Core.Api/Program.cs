using System.Text.Json;
using System.Text.Json.Serialization;
using Hope.Core.Api.Data;
using Hope.Core.Api.Services;
using Hope.Shared.Auth;
using Hope.Shared.Logging;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddHopeSerilog("Core");

builder.Services.AddDbContext<CoreDbContext>(options =>
{
    if (builder.Configuration.GetValue<bool>("Database:UseInMemory"))
    {
        options.UseInMemoryDatabase(builder.Configuration["Database:InMemoryName"] ?? "HopeCore");
        return;
    }

    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});

builder.Services.AddScoped<PetService>();
builder.Services.AddScoped<ShelterService>();
builder.Services.AddHopeJwtAuthentication(builder.Configuration);
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
    await db.Database.EnsureCreatedAsync();
    if (!db.Database.IsInMemory())
    {
        await CoreSchema.EnsurePetColumnsAsync(db);
        await PetSeed.EnsureAsync(db);
    }

    await ShelterSeed.EnsureAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHopeRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "core" })).AllowAnonymous();
app.MapControllers();
app.Run();

public partial class Program;
