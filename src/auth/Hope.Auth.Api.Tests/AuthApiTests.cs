using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Hope.Auth.Api.Tests;

public sealed class AuthApiTests
{
    [Fact]
    public async Task Admin_login_returns_token_and_there_is_no_public_registration()
    {
        await using var app = new AuthFactory();
        var client = app.CreateClient();

        var missing = await client.PostAsync("/api/v1/auth/register", JsonContent.Create(new { login = "guest" }));
        var bad = await client.PostAsJsonAsync("/api/v1/auth/login", new { login = "admin", password = "wrong-password" });
        var ok = await client.PostAsJsonAsync("/api/v1/auth/login", new { login = "admin", password = "change-me-local-admin" });
        var body = await ok.Content.ReadFromJsonAsync<LoginBody>();

        Assert.True(missing.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Unauthorized);
        Assert.Equal(HttpStatusCode.Unauthorized, bad.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(body?.AccessToken));
        Assert.Equal("Bearer", body!.TokenType);
    }

    private sealed class LoginBody
    {
        public string? AccessToken { get; set; }

        public string? TokenType { get; set; }
    }

    private sealed class AuthFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = Guid.NewGuid().ToString("N");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            Environment.SetEnvironmentVariable("Database__UseInMemory", "true");
            Environment.SetEnvironmentVariable("Database__InMemoryName", _databaseName);
        }
    }
}
