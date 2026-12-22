using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Hope.Web.Services;

public sealed class HopeAdminClient(HttpClient http, IOptions<HopeApiOptions> options, AdminSession session)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<bool> LoginAsync(string login, string password, CancellationToken cancellationToken = default)
    {
        var auth = options.Value.AuthBaseUrl.TrimEnd('/');
        var response = await http.PostAsJsonAsync(
            $"{auth}/api/v1/auth/login",
            new { login, password },
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var body = await response.Content.ReadFromJsonAsync<LoginDto>(Json, cancellationToken);
        session.Token = body?.AccessToken;
        return session.IsAuthenticated;
    }

    public async Task<IReadOnlyList<AdminPetListItem>> ListPetsAsync(CancellationToken cancellationToken = default)
    {
        using var request = Authorized(HttpMethod.Get, $"{Core}/api/v1/admin/pets");
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<AdminPetListItem>>(Json, cancellationToken) ?? [];
    }

    public async Task<AdminPetForm?> GetPetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var request = Authorized(HttpMethod.Get, $"{Core}/api/v1/admin/pets/{id}");
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var card = await response.Content.ReadFromJsonAsync<AdminPetCard>(Json, cancellationToken);
        return card is null ? null : AdminPetForm.FromCard(card);
    }

    public async Task<Guid?> SavePetAsync(AdminPetForm form, CancellationToken cancellationToken = default)
    {
        var payload = form.ToWrite();
        using var request = form.Id is { } id
            ? Authorized(HttpMethod.Put, $"{Core}/api/v1/admin/pets/{id}", payload)
            : Authorized(HttpMethod.Post, $"{Core}/api/v1/admin/pets", payload);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var card = await response.Content.ReadFromJsonAsync<AdminPetCard>(Json, cancellationToken);
        return card?.Id;
    }

    public async Task<Guid?> UploadPhotoAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent();
        var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(contentType) ? "image/jpeg" : contentType);
        form.Add(file, "file", fileName);
        using var request = Authorized(HttpMethod.Post, $"{Photos}/api/v1/photos");
        request.Content = form;
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<PhotoCreatedDto>(Json, cancellationToken);
        return body?.PhotoId;
    }

    public async Task<bool> DeletePhotoAsync(Guid photoId, CancellationToken cancellationToken = default)
    {
        using var request = Authorized(HttpMethod.Delete, $"{Photos}/api/v1/photos/{photoId}");
        using var response = await http.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.NotFound;
    }

    public async Task<bool> SetPhotosAsync(
        Guid petId,
        IReadOnlyList<Guid> photoIds,
        Guid? coverPhotoId = null,
        CancellationToken cancellationToken = default)
    {
        var cover = coverPhotoId is { } selected && photoIds.Contains(selected)
            ? selected
            : photoIds.FirstOrDefault();
        var payload = photoIds.Select((photoId, index) => new { photoId, sortOrder = index, isCover = photoId == cover }).ToList();
        using var request = Authorized(HttpMethod.Put, $"{Core}/api/v1/admin/pets/{petId}/photos", payload);
        using var response = await http.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> ArchiveAsync(Guid petId, CancellationToken cancellationToken = default)
    {
        using var request = Authorized(HttpMethod.Post, $"{Core}/api/v1/admin/pets/{petId}/archive");
        using var response = await http.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> RestoreAsync(Guid petId, CancellationToken cancellationToken = default)
    {
        using var request = Authorized(HttpMethod.Post, $"{Core}/api/v1/admin/pets/{petId}/restore");
        using var response = await http.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteAsync(Guid petId, CancellationToken cancellationToken = default)
    {
        using var request = Authorized(HttpMethod.Delete, $"{Core}/api/v1/admin/pets/{petId}");
        using var response = await http.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    private string Core => options.Value.CoreBaseUrl.TrimEnd('/');

    private string Photos => options.Value.PhotosBaseUrl.TrimEnd('/');

    private HttpRequestMessage Authorized(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (!string.IsNullOrWhiteSpace(session.Token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }
}

public sealed class AdminPetListItem
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string SpeciesLabel { get; set; } = "";
    public string Sex { get; set; } = "";
    public string AgeLabel { get; set; } = "";
    public string SizeLabel { get; set; } = "";
    public string StatusLabel { get; set; } = "";
    public Guid? CoverPhotoId { get; set; }
    public bool IsArchived { get; set; }
}

public sealed class AdminPetForm
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = "";
    public string Species { get; set; } = "other";
    public string Sex { get; set; } = "unknown";
    public int AgeMonths { get; set; }
    public string AgeLabel { get; set; } = "";
    public string AgeMode { get; set; } = "age";
    public int AgeYears { get; set; }
    public int AgeRestMonths { get; set; }
    public DateOnly? BirthDate { get; set; }
    public bool AgeApproximate { get; set; }
    public string Size { get; set; } = "medium";
    public string CoatColor { get; set; } = "unknown";
    public string Breed { get; set; } = "";
    public string Status { get; set; } = "lookingForHome";
    public string Character { get; set; } = "";
    public string Story { get; set; } = "";
    public string EnergyLevel { get; set; } = "unknown";
    public string Health { get; set; } = "";
    public string Diseases { get; set; } = "";
    public string Sterilized { get; set; } = "unknown";
    public string Vaccinated { get; set; } = "unknown";
    public string Dewormed { get; set; } = "unknown";
    public string ParasiteTreated { get; set; } = "unknown";
    public string Microchipped { get; set; } = "unknown";
    public string MicrochipNumber { get; set; } = "";
    public string SpecialNeeds { get; set; } = "unknown";
    public string SpecialNeedsDetails { get; set; } = "";
    public string HouseTrained { get; set; } = "unknown";
    public string Children { get; set; } = "unknown";
    public string OtherAnimals { get; set; } = "unknown";
    public string GoodWithCats { get; set; } = "unknown";
    public string GoodWithDogs { get; set; } = "unknown";
    public List<Guid> PhotoIds { get; set; } = [];
    public Guid? CoverPhotoId { get; set; }

    public object ToWrite() => new
    {
        name = Name,
        species = Species,
        sex = Sex,
        ageMonths = AgeMode == "birth" ? AgeMonths : Math.Clamp(AgeYears, 0, 30) * 12 + Math.Clamp(AgeRestMonths, 0, 11),
        birthDate = AgeMode == "birth" ? BirthDate : null,
        ageApproximate = AgeApproximate,
        size = Size,
        coatColor = CoatColor,
        breed = Breed,
        status = Status,
        character = Character,
        story = Story,
        energyLevel = EnergyLevel,
        health = Health,
        diseases = Diseases,
        sterilized = Sterilized,
        vaccinated = Vaccinated,
        dewormed = Dewormed,
        parasiteTreated = ParasiteTreated,
        microchipped = Microchipped,
        microchipNumber = MicrochipNumber,
        specialNeeds = SpecialNeeds,
        specialNeedsDetails = SpecialNeedsDetails,
        houseTrained = HouseTrained,
        children = Children,
        otherAnimals = OtherAnimals,
        goodWithCats = GoodWithCats,
        goodWithDogs = GoodWithDogs,
        photos = PhotoIds.Select((photoId, index) => new
        {
            photoId,
            sortOrder = index,
            isCover = CoverPhotoId == photoId || (CoverPhotoId is null && index == 0)
        })
    };

    public static AdminPetForm FromCard(AdminPetCard card) => new()
    {
        Id = card.Id,
        Name = card.Name,
        Species = card.Species,
        Sex = card.Sex,
        AgeMonths = card.AgeMonths,
        AgeLabel = card.AgeLabel,
        AgeMode = card.BirthDate is null ? "age" : "birth",
        AgeYears = card.AgeMonths / 12,
        AgeRestMonths = card.AgeMonths % 12,
        BirthDate = card.BirthDate,
        AgeApproximate = card.AgeApproximate,
        Size = card.Size,
        CoatColor = string.IsNullOrWhiteSpace(card.CoatColor) ? "unknown" : card.CoatColor,
        Breed = card.Breed,
        Status = card.Status,
        Character = card.Character,
        Story = card.Story,
        EnergyLevel = string.IsNullOrWhiteSpace(card.EnergyLevel) ? "unknown" : card.EnergyLevel,
        Health = card.Health,
        Diseases = card.HealthProfile?.Diseases ?? "",
        Sterilized = ValueOrUnknown(card.HealthProfile?.Sterilized),
        Vaccinated = ValueOrUnknown(card.HealthProfile?.Vaccinated),
        Dewormed = ValueOrUnknown(card.HealthProfile?.Dewormed),
        ParasiteTreated = ValueOrUnknown(card.HealthProfile?.ParasiteTreated),
        Microchipped = ValueOrUnknown(card.HealthProfile?.Microchipped),
        MicrochipNumber = card.HealthProfile?.MicrochipNumber ?? "",
        SpecialNeeds = ValueOrUnknown(card.HealthProfile?.SpecialNeeds),
        SpecialNeedsDetails = card.HealthProfile?.SpecialNeedsDetails ?? "",
        HouseTrained = ValueOrUnknown(card.Compatibility?.HouseTrained),
        Children = ValueOrUnknown(card.Compatibility?.Children),
        OtherAnimals = ValueOrUnknown(card.Compatibility?.OtherAnimals),
        GoodWithCats = ValueOrUnknown(card.Compatibility?.GoodWithCats),
        GoodWithDogs = ValueOrUnknown(card.Compatibility?.GoodWithDogs),
        PhotoIds = card.Photos.OrderBy(x => x.SortOrder).Select(x => x.PhotoId).ToList(),
        CoverPhotoId = card.Photos.FirstOrDefault(x => x.IsCover)?.PhotoId
            ?? card.Photos.OrderBy(x => x.SortOrder).Select(x => (Guid?)x.PhotoId).FirstOrDefault()
    };

    private static string ValueOrUnknown(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "unknown" : value;
}

public sealed class AdminPetCard
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Species { get; set; } = "";
    public string Sex { get; set; } = "";
    public int AgeMonths { get; set; }
    public string AgeLabel { get; set; } = "";
    public DateOnly? BirthDate { get; set; }
    public bool AgeApproximate { get; set; }
    public string Size { get; set; } = "";
    public string CoatColor { get; set; } = "";
    public string Breed { get; set; } = "";
    public string Status { get; set; } = "";
    public string Character { get; set; } = "";
    public string Health { get; set; } = "";
    public string Story { get; set; } = "";
    public string EnergyLevel { get; set; } = "";
    public AdminCompatibilityDto? Compatibility { get; set; }
    public AdminHealthDto? HealthProfile { get; set; }
    public List<PhotoRefDto> Photos { get; set; } = [];
}

public sealed class AdminCompatibilityDto
{
    public string Children { get; set; } = "";
    public string OtherAnimals { get; set; } = "";
    public string GoodWithCats { get; set; } = "";
    public string GoodWithDogs { get; set; } = "";
    public string HouseTrained { get; set; } = "";
}

public sealed class AdminHealthDto
{
    public string Sterilized { get; set; } = "";
    public string Vaccinated { get; set; } = "";
    public string Dewormed { get; set; } = "";
    public string ParasiteTreated { get; set; } = "";
    public string Microchipped { get; set; } = "";
    public string MicrochipNumber { get; set; } = "";
    public string SpecialNeeds { get; set; } = "";
    public string SpecialNeedsDetails { get; set; } = "";
    public string Diseases { get; set; } = "";
}

file sealed class LoginDto
{
    public string? AccessToken { get; set; }
}

file sealed class PhotoCreatedDto
{
    public Guid PhotoId { get; set; }
}
