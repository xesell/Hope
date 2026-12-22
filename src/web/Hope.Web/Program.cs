using System.Net.Http.Json;
using Hope.Web.Components;
using Hope.Web.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddHubOptions(options => options.MaximumReceiveMessageSize = 64 * 1024 * 1024);

builder.Services.Configure<HopeApiOptions>(builder.Configuration.GetSection(HopeApiOptions.SectionName));
builder.Services.AddHttpClient<HopeCatalogClient>();
builder.Services.AddHttpClient<HopeAdminClient>();
builder.Services.AddHttpClient("photos");
builder.Services.AddHttpClient("auth");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AdminSession>();
builder.Services.AddScoped<HopeWhatsApp>();
builder.Services.AddSingleton<HopeAssets>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapPost("/admin/login", async (
    HttpContext context,
    IHttpClientFactory factory,
    IOptions<HopeApiOptions> options,
    CancellationToken cancellationToken) =>
{
    var form = await context.Request.ReadFormAsync(cancellationToken);
    var login = form["login"].ToString();
    var password = form["password"].ToString();
    if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
    {
        return Results.Redirect("/admin?error=wrong");
    }

    var auth = options.Value.AuthBaseUrl.TrimEnd('/');
    var client = factory.CreateClient("auth");
    using var response = await client.PostAsJsonAsync(
        $"{auth}/api/v1/auth/login",
        new { login, password },
        cancellationToken);
    if (!response.IsSuccessStatusCode)
    {
        return Results.Redirect("/admin?error=wrong");
    }

    var body = await response.Content.ReadFromJsonAsync<LoginCookieResponse>(cancellationToken);
    if (string.IsNullOrWhiteSpace(body?.AccessToken))
    {
        return Results.Redirect("/admin?error=wrong");
    }

    context.Response.Cookies.Append(AdminSession.CookieName, body.AccessToken, new CookieOptions
    {
        HttpOnly = true,
        IsEssential = true,
        SameSite = SameSiteMode.Lax,
        Secure = false,
        MaxAge = TimeSpan.FromHours(8)
    });
    return Results.Redirect("/admin/menu");
}).DisableAntiforgery();

app.MapGet("/admin/logout", (HttpContext context) =>
{
    context.Response.Cookies.Delete(AdminSession.CookieName);
    return Results.Redirect("/admin");
});

app.MapGet("/media/{id:guid}", async (
    Guid id,
    IHttpClientFactory factory,
    Microsoft.Extensions.Options.IOptions<HopeApiOptions> options,
    CancellationToken cancellationToken,
    bool thumb = false) =>
{
    var photos = options.Value.PhotosBaseUrl.TrimEnd('/');
    var path = thumb ? $"/api/v1/photos/{id}/thumb" : $"/api/v1/photos/{id}/file";
    var client = factory.CreateClient("photos");
    using var response = await client.GetAsync($"{photos}{path}", cancellationToken);
    if (!response.IsSuccessStatusCode)
    {
        return Results.NotFound();
    }

    var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
    var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
    return Results.File(bytes, contentType);
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

file sealed class LoginCookieResponse
{
    public string? AccessToken { get; set; }
}
