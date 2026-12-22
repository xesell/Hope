using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Hope.Shared.Auth;

public static class HopeJwt
{
    public const string AdminRole = "Admin";

    public static IServiceCollection AddHopeJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var (issuer, audience, secret) = Read(configuration);
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                    ValidateLifetime = true,
                    RoleClaimType = "role",
                    NameClaimType = "sub",
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .RequireRole(AdminRole)
                .Build();
        });
        return services;
    }

    public static string CreateAdminToken(IConfiguration configuration, Guid adminId, string login)
    {
        var (issuer, audience, secret) = Read(configuration);
        var minutes = int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var parsed) && parsed > 0
            ? parsed
            : 15;
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, adminId.ToString()),
                new Claim("login", login),
                new Claim("role", AdminRole)
            ],
            expires: DateTime.UtcNow.AddMinutes(minutes),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static int AccessTokenSeconds(IConfiguration configuration)
    {
        var minutes = int.TryParse(configuration["Jwt:AccessTokenMinutes"], out var parsed) && parsed > 0
            ? parsed
            : 15;
        return minutes * 60;
    }

    private static (string Issuer, string Audience, string Secret) Read(IConfiguration configuration)
    {
        var issuer = configuration["Jwt:Issuer"] ?? "";
        var audience = configuration["Jwt:Audience"] ?? "";
        var secret = configuration["Jwt:SecretKey"] ?? "";
        if (issuer.Length == 0 || audience.Length == 0 || secret.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Issuer, Jwt:Audience and Jwt:SecretKey (min 32 characters) are required.");
        }

        return (issuer, audience, secret);
    }
}
