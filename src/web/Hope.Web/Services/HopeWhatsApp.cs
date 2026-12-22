using Microsoft.AspNetCore.Components;

namespace Hope.Web.Services;

public sealed class HopeWhatsApp(IConfiguration configuration, NavigationManager navigation)
{
    public const string SettingName = "Hope:WhatsAppPhone";

    public const string MissingContactText = "Контакт пока не указан";

    public bool IsConfigured => Digits.Length > 0;

    public string? UrlFor(string petName, string petPath)
    {
        if (!IsConfigured)
        {
            return null;
        }

        var link = navigation.ToAbsoluteUri(petPath).ToString();
        var message = $"здравствуйте, интересует {petName.Trim()} {link}";
        return $"https://wa.me/{Digits}?text={Uri.EscapeDataString(message)}";
    }

    private string Digits =>
        new((configuration[SettingName] ?? string.Empty).Where(char.IsDigit).ToArray());
}
