using Hope.Web.Components;
using Hope.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.Configure<HopeApiOptions>(builder.Configuration.GetSection(HopeApiOptions.SectionName));
builder.Services.AddHttpClient<HopeCatalogClient>();
builder.Services.AddHttpClient<HopeAdminClient>();
builder.Services.AddHttpClient("photos");
builder.Services.AddScoped<AdminSession>();
builder.Services.AddSingleton<HopeAssets>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapGet("/media/{id:guid}", async (
    Guid id,
    bool thumb,
    IHttpClientFactory factory,
    Microsoft.Extensions.Options.IOptions<HopeApiOptions> options,
    CancellationToken cancellationToken) =>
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
