using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Hope.Web.Services;

public sealed class HopeApiOptions
{
    public const string SectionName = "HopeApi";

    public string CoreBaseUrl { get; set; } = "http://localhost:5022";

    public string PhotosBaseUrl { get; set; } = "http://localhost:5023";
}

public sealed class HopeCatalogClient(HttpClient http, IOptions<HopeApiOptions> options)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<HomePet>> GetHomePetsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var core = options.Value.CoreBaseUrl.TrimEnd('/');
            var pets = await http.GetFromJsonAsync<List<PetListDto>>(
                $"{core}/api/v1/pets?status=lookingForHome",
                Json,
                cancellationToken);

            if (pets is null || pets.Count == 0)
            {
                return HomePet.Demo;
            }

            var cards = new List<HomePet>();
            foreach (var pet in pets.Take(4))
            {
                var detail = await TryGetCardAsync(core, pet.Id, cancellationToken);
                var image = await TryGetPhotoAsync(pet.CoverPhotoId, cancellationToken)
                    ?? HomePet.DemoImage(cards.Count);
                cards.Add(new HomePet(
                    pet.Id.ToString(),
                    pet.Name,
                    string.IsNullOrWhiteSpace(pet.SpeciesLabel) ? "Питомец" : pet.SpeciesLabel,
                    pet.Sex,
                    BuildMeta(pet, detail?.Character),
                    image,
                    $"/pets/{pet.Id}"));
            }

            return cards;
        }
        catch (Exception)
        {
            return HomePet.Demo;
        }
    }

    public async Task<ShelterDto?> GetShelterAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var core = options.Value.CoreBaseUrl.TrimEnd('/');
            return await http.GetFromJsonAsync<ShelterDto>($"{core}/api/v1/shelter", Json, cancellationToken);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<PetCardDto?> TryGetCardAsync(string core, Guid id, CancellationToken cancellationToken)
    {
        try
        {
            return await http.GetFromJsonAsync<PetCardDto>($"{core}/api/v1/pets/{id}", Json, cancellationToken);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private async Task<string?> TryGetPhotoAsync(Guid? photoId, CancellationToken cancellationToken)
    {
        if (photoId is null)
        {
            return null;
        }

        try
        {
            var photos = options.Value.PhotosBaseUrl.TrimEnd('/');
            var link = await http.GetFromJsonAsync<PhotoLinkDto>(
                $"{photos}/api/v1/photos/{photoId}",
                Json,
                cancellationToken);
            return string.IsNullOrWhiteSpace(link?.ThumbnailUrl) ? link?.Url : link.ThumbnailUrl;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string BuildMeta(PetListDto pet, string? character)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(pet.AgeLabel))
        {
            parts.Add(pet.AgeLabel);
        }

        if (!string.IsNullOrWhiteSpace(pet.SizeLabel))
        {
            parts.Add(pet.SizeLabel);
        }

        if (!string.IsNullOrWhiteSpace(character))
        {
            parts.Add(character);
        }

        return string.Join(" · ", parts);
    }
}

public sealed record HomePet(
    string Id,
    string Name,
    string SpeciesLabel,
    string Sex,
    string Meta,
    string ImageUrl,
    string Href)
{
    public static IReadOnlyList<HomePet> Demo { get; } =
    [
        new("laima", "Лайма", "Собака", "female", "2 года · Средний размер · Добрая, активная", "/images/pets/laima.jpg", "/pets"),
        new("ryzhik", "Рыжик", "Кот", "male", "1 год · Ласковый, общительный", "/images/pets/ryzhik.jpg", "/pets"),
        new("tim", "Тим", "Собака", "male", "3 года · Спокойный, дружелюбный", "/images/pets/tim.jpg", "/pets"),
        new("margo", "Марго", "Кошка", "female", "8 месяцев · Игривая, нежная", "/images/pets/margo.jpg", "/pets")
    ];

    public static string DemoImage(int index) => Demo[index % Demo.Count].ImageUrl;
}

public sealed class PetListDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string SpeciesLabel { get; set; } = "";
    public string Sex { get; set; } = "";
    public string AgeLabel { get; set; } = "";
    public string SizeLabel { get; set; } = "";
    public Guid? CoverPhotoId { get; set; }
}

public sealed class PetCardDto
{
    public string Character { get; set; } = "";
}

public sealed class PhotoLinkDto
{
    public string? Url { get; set; }
    public string? ThumbnailUrl { get; set; }
}

public sealed class ShelterDto
{
    public string Name { get; set; } = "";
    public string About { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
    public string AdoptionRules { get; set; } = "";
    public string HelpRequisites { get; set; } = "";
}
