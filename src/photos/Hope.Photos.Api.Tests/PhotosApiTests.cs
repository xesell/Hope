using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Hope.Photos.Api.Tests;

public sealed class PhotosApiTests
{
    private const string Secret = "test-secret-key-min-32-characters-long";

    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");

    [Fact]
    public async Task Admin_uploads_and_deletes_a_photo_public_can_read_the_link()
    {
        await using var app = new PhotosFactory();
        var admin = app.CreateClient();
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token("Admin"));
        var anonymous = app.CreateClient();

        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(Png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", "pet.png");

        var created = await admin.PostAsync("/api/v1/photos", form);
        var body = await created.Content.ReadFromJsonAsync<PhotoBody>();
        var denied = await anonymous.PostAsync("/api/v1/photos", new MultipartFormDataContent());
        var link = await anonymous.GetAsync($"/api/v1/photos/{body!.PhotoId}");
        var deleted = await admin.DeleteAsync($"/api/v1/photos/{body.PhotoId}");
        var missing = await anonymous.GetAsync($"/api/v1/photos/{body.PhotoId}");

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.StartsWith("memory://pets/", body.Url);
        Assert.StartsWith("memory://pets/", body.ThumbnailUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal(HttpStatusCode.OK, link.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        using var second = new MultipartFormDataContent();
        var again = new ByteArrayContent(Png);
        again.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        second.Add(again, "file", "pet.png");
        var uploaded = await admin.PostAsync("/api/v1/photos", second);
        var uploadedBody = await uploaded.Content.ReadFromJsonAsync<PhotoBody>();
        var unauthDelete = await anonymous.DeleteAsync($"/api/v1/photos/{uploadedBody!.PhotoId}");
        var stillThere = await anonymous.GetAsync($"/api/v1/photos/{uploadedBody.PhotoId}/file");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthDelete.StatusCode);
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task Uploaded_photo_is_cropped_to_the_shared_square()
    {
        await using var app = new PhotosFactory();
        var admin = app.CreateClient();
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token("Admin"));

        using var image = new Image<Rgba32>(800, 400);
        await using var source = new MemoryStream();
        await image.SaveAsJpegAsync(source);
        source.Position = 0;

        using var form = new MultipartFormDataContent();
        var file = new StreamContent(source);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "file", "wide.jpg");

        var created = await admin.PostAsync("/api/v1/photos", form);
        var body = await created.Content.ReadFromJsonAsync<PhotoBody>();
        var display = await admin.GetByteArrayAsync($"/api/v1/photos/{body!.PhotoId}/file");
        var thumb = await admin.GetByteArrayAsync($"/api/v1/photos/{body.PhotoId}/thumb");

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal((1080, 1080), JpegSize(display));
        Assert.Equal((480, 480), JpegSize(thumb));
    }

    private static (int Width, int Height) JpegSize(byte[] data)
    {
        using var image = Image.Load(data);
        return (image.Width, image.Height);
    }

    private static string Token(string role)
    {
        var token = new JwtSecurityToken(
            issuer: "hope-test",
            audience: "hope-test",
            claims: [new Claim("role", role), new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString())],
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret)),
                SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class PhotoBody
    {
        public Guid PhotoId { get; set; }

        public string? Url { get; set; }

        public string? ThumbnailUrl { get; set; }
    }

    private sealed class PhotosFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = Guid.NewGuid().ToString("N");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            Environment.SetEnvironmentVariable("Database__UseInMemory", "true");
            Environment.SetEnvironmentVariable("Database__InMemoryName", _databaseName);
            Environment.SetEnvironmentVariable("Storage__UseMemory", "true");
            Environment.SetEnvironmentVariable("Jwt__Issuer", "hope-test");
            Environment.SetEnvironmentVariable("Jwt__Audience", "hope-test");
            Environment.SetEnvironmentVariable("Jwt__SecretKey", Secret);
        }
    }
}
