namespace Hope.Web.Services;

public sealed class AdminSession
{
    public const string CookieName = "hope_admin";

    public string? Token { get; set; }

    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token);
}
