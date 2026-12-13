using Hope.Photos.Api.Data;
using Hope.Photos.Api.Storage;
using Hope.Shared.Auth;
using Hope.Shared.Logging;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddHopeSerilog("Photos");

builder.Services.AddDbContext<PhotoDbContext>(options =>
{
    if (builder.Configuration.GetValue<bool>("Database:UseInMemory"))
    {
        options.UseInMemoryDatabase(builder.Configuration["Database:InMemoryName"] ?? "HopePhotos");
        return;
    }

    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});

if (builder.Configuration.GetValue<bool>("Storage:UseMemory"))
{
    builder.Services.AddSingleton<IPhotoObjectStore, MemoryPhotoObjectStore>();
}
else
{
    builder.Services.AddSingleton<IPhotoObjectStore, S3PhotoObjectStore>();
}

builder.Services.AddHopeJwtAuthentication(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PhotoDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHopeRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "photos" }));
app.MapControllers();
app.Run();

public partial class Program;
