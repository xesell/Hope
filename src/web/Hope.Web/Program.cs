using Hope.Web.Components;
using Hope.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.Configure<HopeApiOptions>(builder.Configuration.GetSection(HopeApiOptions.SectionName));
builder.Services.AddHttpClient<HopeCatalogClient>();
builder.Services.AddSingleton<HopeAssets>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
