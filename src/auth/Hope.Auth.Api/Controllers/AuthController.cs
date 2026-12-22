using Hope.Auth.Api.Data;
using Hope.Shared.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hope.Auth.Api.Controllers;

public sealed class LoginRequest
{
    public string? Login { get; set; }

    public string? Password { get; set; }
}

public sealed class LoginResponse
{
    public string AccessToken { get; set; } = "";

    public string TokenType { get; set; } = "Bearer";

    public int ExpiresIn { get; set; }
}

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(AuthDbContext db, IConfiguration configuration) : ControllerBase
{
    private readonly PasswordHasher<AdminAccount> _hasher = new();

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["login"] = ["Укажите логин и пароль."]
            })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Проверьте поля"
            });
        }

        var login = request.Login.Trim();
        var expectedLogin = (configuration["Admin:Login"] ?? "").Trim();
        var expectedPassword = configuration["Admin:Password"] ?? "";
        var loginMatches = string.Equals(login, expectedLogin, StringComparison.Ordinal);
        var passwordMatches = expectedPassword.Length > 0 &&
            string.Equals(request.Password, expectedPassword, StringComparison.Ordinal);
        if (!loginMatches || !passwordMatches)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Неверный логин или пароль."
            });
        }

        var admin = await db.Admins.FirstOrDefaultAsync(x => x.Login == login, cancellationToken);
        var adminId = admin?.Id ?? Guid.Parse("11111111-1111-4111-8111-111111111111");
        if (admin is not null &&
            _hasher.VerifyHashedPassword(admin, admin.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            admin.PasswordHash = _hasher.HashPassword(admin, request.Password);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Ok(new LoginResponse
        {
            AccessToken = HopeJwt.CreateAdminToken(configuration, adminId, login),
            ExpiresIn = HopeJwt.AccessTokenSeconds(configuration)
        });
    }
}
