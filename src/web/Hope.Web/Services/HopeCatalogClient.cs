using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Hope.Web.Services;

public sealed class HopeApiOptions
{
    public const string SectionName = "HopeApi";

    public string CoreBaseUrl { get; set; } = "http://localhost:5022";

    public string PhotosBaseUrl { get; set; } = "http://localhost:5023";

    public string AuthBaseUrl { get; set; } = "http://localhost:5021";
}

public sealed class HopeCatalogClient(HttpClient http, IOptions<HopeApiOptions> options)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<HomePet>> GetHomePetsAsync(CancellationToken cancellationToken = default)
    {
        var pets = await GetCatalogAsync(null, null, null, cancellationToken);
        return pets.Count == 0 ? HomePet.Demo : pets.Take(4).ToList();
    }

    public async Task<IReadOnlyList<HomePet>> GetCatalogAsync(
        string? species,
        string? sex,
        string? coatColor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var core = options.Value.CoreBaseUrl.TrimEnd('/');
            var query = new List<string> { "status=lookingForHome" };
            if (!string.IsNullOrWhiteSpace(species))
            {
                query.Add($"species={Uri.EscapeDataString(species)}");
            }

            if (!string.IsNullOrWhiteSpace(sex))
            {
                query.Add($"sex={Uri.EscapeDataString(sex)}");
            }

            if (!string.IsNullOrWhiteSpace(coatColor))
            {
                query.Add($"coatColor={Uri.EscapeDataString(coatColor)}");
            }

            var pets = await http.GetFromJsonAsync<List<PetListDto>>(
                $"{core}/api/v1/pets?{string.Join("&", query)}",
                Json,
                cancellationToken);

            if (pets is null || pets.Count == 0)
            {
                return FilterDemo(species, sex, coatColor);
            }

            var cards = new List<HomePet>();
            foreach (var pet in pets)
            {
                var detail = await TryGetCardAsync(core, pet.Id, cancellationToken);
                cards.Add(ToHomePet(pet, detail?.Character, cards.Count));
            }

            return cards;
        }
        catch (Exception)
        {
            return FilterDemo(species, sex, coatColor);
        }
    }

    public async Task<IReadOnlyList<HomePet>> GetFoundPetsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var core = options.Value.CoreBaseUrl.TrimEnd('/');
            var pets = await http.GetFromJsonAsync<List<PetListDto>>(
                $"{core}/api/v1/pets/found",
                Json,
                cancellationToken);
            if (pets is null || pets.Count == 0)
            {
                return [];
            }

            var cards = new List<HomePet>();
            foreach (var pet in pets)
            {
                cards.Add(ToHomePet(pet, pet.StatusLabel, cards.Count));
            }

            return cards;
        }
        catch (Exception)
        {
            return [];
        }
    }

    public async Task<PetPageModel?> GetPetAsync(string id, CancellationToken cancellationToken = default)
    {
        if (HomePet.TryDemo(id, out var demo))
        {
            return demo;
        }

        if (!Guid.TryParse(id, out var petId))
        {
            return null;
        }

        try
        {
            var core = options.Value.CoreBaseUrl.TrimEnd('/');
            var card = await http.GetFromJsonAsync<PetCardDto>($"{core}/api/v1/pets/{petId}", Json, cancellationToken);
            if (card is null)
            {
                return null;
            }

            var photos = new List<string>();
            foreach (var photo in card.Photos.OrderBy(x => x.SortOrder))
            {
                photos.Add($"/media/{photo.PhotoId}");
            }

            if (photos.Count == 0)
            {
                photos.Add(HomePet.FallbackImage(card.Name, 0));
            }

            return PetPageModel.FromCard(card, photos);
        }
        catch (Exception)
        {
            return HomePet.TryDemoByGuid(petId, out var seeded) ? seeded : null;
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

    private static HomePet ToHomePet(PetListDto pet, string? character, int index) =>
        new(
            pet.Id.ToString(),
            pet.Name,
            string.IsNullOrWhiteSpace(pet.SpeciesLabel) ? "Питомец" : pet.SpeciesLabel,
            pet.Sex,
            BuildMeta(pet, character),
            pet.CoverPhotoId is { } photoId ? $"/media/{photoId}?thumb=true" : HomePet.FallbackImage(pet.Name, index),
            $"/pets/{pet.Id}",
            pet.Species,
            pet.CoatColor);

    private static IReadOnlyList<HomePet> FilterDemo(string? species, string? sex, string? coatColor) =>
        HomePet.Demo.Where(pet =>
                Matches(pet.Species, species) &&
                Matches(pet.Sex, sex) &&
                Matches(pet.CoatColor, coatColor))
            .ToList();

    private static bool Matches(string value, string? filter) =>
        string.IsNullOrWhiteSpace(filter) ||
        string.Equals(value, filter, StringComparison.OrdinalIgnoreCase);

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

        if (!string.IsNullOrWhiteSpace(pet.CoatColorLabel) && pet.CoatColorLabel != "не указан")
        {
            parts.Add(pet.CoatColorLabel);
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
    string Href,
    string Species = "",
    string CoatColor = "")
{
    public static IReadOnlyList<HomePet> Demo { get; } =
    [
        new("laima", "Лайма", "Собака", "female", "2 года · Средний размер · Добрая, активная", "/images/pets/laima.jpg", "/pets/laima", "dog", "brown"),
        new("ryzhik", "Рыжик", "Кот", "male", "1 год · Ласковый, общительный", "/images/pets/ryzhik.jpg", "/pets/ryzhik", "cat", "ginger"),
        new("tim", "Тим", "Собака", "male", "3 года · Спокойный, дружелюбный", "/images/pets/tim.jpg", "/pets/tim", "dog", "black"),
        new("margo", "Марго", "Кошка", "female", "8 месяцев · Игривая, нежная", "/images/pets/margo.jpg", "/pets/margo", "cat", "spotted")
    ];

    public static string DemoImage(int index) => Demo[index % Demo.Count].ImageUrl;

    public static string FallbackImage(string name, int index) => name switch
    {
        "Лайма" => "/images/pets/laima.jpg",
        "Рыжик" => "/images/pets/ryzhik.jpg",
        "Тим" => "/images/pets/tim.jpg",
        "Марго" => "/images/pets/margo.jpg",
        _ => DemoImage(index)
    };

    public static bool TryDemo(string id, out PetPageModel pet)
    {
        pet = null!;
        var card = Demo.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
        if (card is null)
        {
            return false;
        }

        pet = PetPageModel.FromDemo(card);
        return true;
    }

    public static bool TryDemoByGuid(Guid id, out PetPageModel pet)
    {
        var slug = id.ToString() switch
        {
            "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1" => "laima",
            "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2" => "ryzhik",
            "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa3" => "tim",
            "aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa4" => "margo",
            _ => null
        };
        if (slug is null)
        {
            pet = null!;
            return false;
        }

        return TryDemo(slug, out pet);
    }
}

public sealed class PetPageModel
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string SpeciesLabel { get; set; } = "";
    public string SexLabel { get; set; } = "";
    public string AgeLabel { get; set; } = "";
    public string SizeLabel { get; set; } = "";
    public string CoatColorLabel { get; set; } = "";
    public string Breed { get; set; } = "";
    public string StatusLabel { get; set; } = "";
    public string Character { get; set; } = "";
    public string Story { get; set; } = "";
    public string EnergyLevelLabel { get; set; } = "";
    public string Health { get; set; } = "";
    public string Diseases { get; set; } = "";
    public string SterilizedLabel { get; set; } = "";
    public string VaccinatedLabel { get; set; } = "";
    public string DewormedLabel { get; set; } = "";
    public string ParasiteTreatedLabel { get; set; } = "";
    public string MicrochippedLabel { get; set; } = "";
    public string MicrochipNumber { get; set; } = "";
    public string SpecialNeedsLabel { get; set; } = "";
    public string SpecialNeedsDetails { get; set; } = "";
    public string HouseTrainedLabel { get; set; } = "";
    public string ChildrenLabel { get; set; } = "";
    public string OtherAnimalsLabel { get; set; } = "";
    public string GoodWithCatsLabel { get; set; } = "";
    public string GoodWithDogsLabel { get; set; } = "";
    public string? WhatsAppUrl { get; set; }
    public IReadOnlyList<string> Photos { get; set; } = [];

    public static PetPageModel FromCard(PetCardDto card, IReadOnlyList<string> photos) => new()
    {
        Id = card.Id.ToString(),
        Name = card.Name,
        SpeciesLabel = card.SpeciesLabel,
        SexLabel = card.SexLabel,
        AgeLabel = card.AgeLabel,
        SizeLabel = card.SizeLabel,
        CoatColorLabel = card.CoatColorLabel,
        Breed = card.Breed,
        StatusLabel = card.StatusLabel,
        Character = card.Character,
        Story = card.Story,
        EnergyLevelLabel = card.EnergyLevelLabel,
        Health = card.Health,
        Diseases = card.HealthProfile?.Diseases ?? "",
        SterilizedLabel = card.HealthProfile?.SterilizedLabel ?? "",
        VaccinatedLabel = card.HealthProfile?.VaccinatedLabel ?? "",
        DewormedLabel = card.HealthProfile?.DewormedLabel ?? "",
        ParasiteTreatedLabel = card.HealthProfile?.ParasiteTreatedLabel ?? "",
        MicrochippedLabel = card.HealthProfile?.MicrochippedLabel ?? "",
        MicrochipNumber = card.HealthProfile?.MicrochipNumber ?? "",
        SpecialNeedsLabel = card.HealthProfile?.SpecialNeedsLabel ?? "",
        SpecialNeedsDetails = card.HealthProfile?.SpecialNeedsDetails ?? "",
        HouseTrainedLabel = card.Compatibility?.HouseTrainedLabel ?? "",
        ChildrenLabel = card.Compatibility?.ChildrenLabel ?? "",
        OtherAnimalsLabel = card.Compatibility?.OtherAnimalsLabel ?? "",
        GoodWithCatsLabel = card.Compatibility?.GoodWithCatsLabel ?? "",
        GoodWithDogsLabel = card.Compatibility?.GoodWithDogsLabel ?? "",
        WhatsAppUrl = card.AdoptionInquiry?.WhatsAppUrl,
        Photos = photos
    };

    public static PetPageModel FromDemo(HomePet pet) => new()
    {
        Id = pet.Id,
        Name = pet.Name,
        SpeciesLabel = pet.SpeciesLabel,
        SexLabel = pet.Sex is "female" ? "девочка" : "мальчик",
        AgeLabel = pet.Meta.Split('·')[0].Trim(),
        SizeLabel = pet.Species is "dog" ? "средний" : "маленький",
        CoatColorLabel = pet.CoatColor switch
        {
            "brown" => "коричневый",
            "ginger" => "рыжий",
            "black" => "чёрный",
            "spotted" => "пятнистый",
            _ => "не указан"
        },
        StatusLabel = "ищет дом",
        Character = pet.Meta,
        Story = $"{pet.Name} ищет дом.",
        Photos = [pet.ImageUrl]
    };
}

public sealed class PetListDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Species { get; set; } = "";
    public string SpeciesLabel { get; set; } = "";
    public string Sex { get; set; } = "";
    public string AgeLabel { get; set; } = "";
    public string SizeLabel { get; set; } = "";
    public string CoatColor { get; set; } = "";
    public string CoatColorLabel { get; set; } = "";
    public string StatusLabel { get; set; } = "";
    public Guid? CoverPhotoId { get; set; }
}

public sealed class PetCardDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string SpeciesLabel { get; set; } = "";
    public string SexLabel { get; set; } = "";
    public string AgeLabel { get; set; } = "";
    public string SizeLabel { get; set; } = "";
    public string CoatColorLabel { get; set; } = "";
    public string Breed { get; set; } = "";
    public string StatusLabel { get; set; } = "";
    public string Character { get; set; } = "";
    public string Health { get; set; } = "";
    public string Story { get; set; } = "";
    public string EnergyLevelLabel { get; set; } = "";
    public CompatibilityDto? Compatibility { get; set; }
    public HealthProfileDto? HealthProfile { get; set; }
    public List<PhotoRefDto> Photos { get; set; } = [];
    public AdoptionDto? AdoptionInquiry { get; set; }
}

public sealed class CompatibilityDto
{
    public string ChildrenLabel { get; set; } = "";
    public string OtherAnimalsLabel { get; set; } = "";
    public string GoodWithCatsLabel { get; set; } = "";
    public string GoodWithDogsLabel { get; set; } = "";
    public string HouseTrainedLabel { get; set; } = "";
}

public sealed class HealthProfileDto
{
    public string SterilizedLabel { get; set; } = "";
    public string VaccinatedLabel { get; set; } = "";
    public string DewormedLabel { get; set; } = "";
    public string ParasiteTreatedLabel { get; set; } = "";
    public string MicrochippedLabel { get; set; } = "";
    public string MicrochipNumber { get; set; } = "";
    public string SpecialNeedsLabel { get; set; } = "";
    public string SpecialNeedsDetails { get; set; } = "";
    public string Diseases { get; set; } = "";
}

public sealed class PhotoRefDto
{
    public Guid PhotoId { get; set; }
    public int SortOrder { get; set; }
}

public sealed class AdoptionDto
{
    public string? WhatsAppUrl { get; set; }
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
