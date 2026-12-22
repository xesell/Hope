using Hope.Auth.Api.Data;
using Hope.Shared.Auth;
using Hope.Shared.Logging;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddHopeSerilog("Auth");

var adminLogin = (builder.Configuration["Admin:Login"] ?? "").Trim();
var adminPassword = builder.Configuration["Admin:Password"] ?? "";
if (adminLogin.Length == 0)
{
    throw new InvalidOperationException("Admin:Login is required.");
}

if (builder.Environment.IsProduction() &&
    (adminPassword.Length < 12 || adminPassword == "change-me-local-admin"))
{
    throw new InvalidOperationException("Admin:Password must be set from the environment in Production.");
}

builder.Services.AddDbContext<AuthDbContext>(options =>
{
    if (builder.Configuration.GetValue<bool>("Database:UseInMemory"))
    {
        options.UseInMemoryDatabase(builder.Configuration["Database:InMemoryName"] ?? "HopeAuth");
        return;
    }

    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
});
builder.Services.AddHopeJwtAuthentication(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    await db.Database.EnsureCreatedAsync();
    var hasher = new PasswordHasher<AdminAccount>();
    var admin = await db.Admins.FirstOrDefaultAsync(x => x.Login == adminLogin);
    if (admin is null && !await db.Admins.AnyAsync())
    {
        admin = new AdminAccount
        {
            Id = Guid.NewGuid(),
            Login = adminLogin,
            CreatedAt = DateTimeOffset.UtcNow
        };
        admin.PasswordHash = hasher.HashPassword(admin, adminPassword);
        db.Admins.Add(admin);
        await db.SaveChangesAsync();
    }
    else if (admin is not null &&
             adminPassword.Length > 0 &&
             hasher.VerifyHashedPassword(admin, admin.PasswordHash, adminPassword) == PasswordVerificationResult.Failed)
    {
        admin.PasswordHash = hasher.HashPassword(admin, adminPassword);
        await db.SaveChangesAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHopeRequestLogging();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "auth" })).AllowAnonymous();
app.MapControllers();
app.Run();

public partial class Program;
