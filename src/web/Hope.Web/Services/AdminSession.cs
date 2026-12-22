using Microsoft.AspNetCore.Components;

namespace Hope.Web.Services;

public sealed class AdminSession
{
    public const string CookieName = "hope_admin";

    public string? Token { get; set; }

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token);

    public void Restore(PersistentComponentState state, IHttpContextAccessor httpContextAccessor)
    {
        if (IsAuthenticated)
        {
            return;
        }

        if (state.TryTakeFromJson<string>("hope-admin-token", out var restored) &&
            !string.IsNullOrWhiteSpace(restored))
        {
            Token = restored;
            return;
        }

        var cookie = httpContextAccessor.HttpContext?.Request.Cookies[CookieName];
        if (!string.IsNullOrWhiteSpace(cookie))
        {
            Token = cookie;
        }
    }

    public void Persist(PersistentComponentState state)
    {
        try
        {
            state.PersistAsJson("hope-admin-token", Token ?? "");
        }
        catch (ArgumentException)
        {
        }
    }
}
