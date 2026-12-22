using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hope.Core.Api.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;

namespace Hope.Core.Api.Tests;

public sealed class CoreApiTests
{
    private const string Secret = "test-secret-key-min-32-characters-long";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    static CoreApiTests()
    {
        Json.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    }

    [Fact]
    public async Task Health_is_public()
    {
        await using var app = NewApp();
        var response = await app.CreateClient().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Catalog_filters_species_sex_age_and_size()
    {
        await using var app = NewApp();
        var client = AdminClient(app);
        await CreatePet(client, "Барсик", "cat", "male", 14, "medium", "lookingForHome");
        await CreatePet(client, "Шарик", "dog", "male", 14, "medium", "lookingForHome");
        await CreatePet(client, "Муся", "cat", "female", 14, "medium", "lookingForHome");
        await CreatePet(client, "Старичок", "cat", "male", 100, "large", "foundHome");

        var response = await app.CreateClient().GetAsync("/api/v1/pets?species=кошка&sex=мальчик&ageGroup=young&size=средний");
        var items = await response.Content.ReadFromJsonAsync<List<PetListItemResponse>>(Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(items);
        Assert.Single(items);
        Assert.Equal("Барсик", items[0].Name);
        Assert.Equal("ищет дом", items[0].StatusLabel);
        Assert.Equal("от 6 месяцев до 2 лет", items[0].AgeGroupLabel);
    }

    [Fact]
    public async Task Card_exposes_profile_fields_photo_refs_and_whatsapp_message()
    {
        await using var app = NewApp();
        var admin = AdminClient(app);
        await admin.PutAsJsonAsync("/api/v1/admin/shelter", new
        {
            name = "Приют Надежда",
            about = "Мы помогаем животным.",
            phone = "+77001112233",
            whatsAppPhone = "+7 700 111 22 33",
            adoptionRules = "Знакомство обязательно.",
            helpRequisites = "Kaspi 123",
            needs = new[] { new { title = "Корм", details = "Сухой корм", isActive = true, sortOrder = 1 } }
        });

        var photoId = Guid.NewGuid();
        var created = await admin.PostAsJsonAsync("/api/v1/admin/pets", new
        {
            name = "Барсик",
            species = "cat",
            sex = "male",
            ageMonths = 14,
            ageLabel = "1 год",
            size = "medium",
            character = "ласковый",
            health = "привит",
            children = "yes",
            otherAnimals = "no",
            story = "Жил на улице.",
            status = "reserved",
            photos = new[] { new { photoId, sortOrder = 0, isCover = true } }
        });
        var card = await created.Content.ReadFromJsonAsync<PetCardResponse>(Json);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(card);
        Assert.Equal("ласковый", card.Character);
        Assert.Equal("привит", card.Health);
        Assert.Equal("Жил на улице.", card.Story);
        Assert.Equal("да", card.Compatibility.ChildrenLabel);
        Assert.Equal("нет", card.Compatibility.OtherAnimalsLabel);
        Assert.Equal("забронирован", card.StatusLabel);
        Assert.Equal(photoId, card.Photos[0].PhotoId);
        Assert.Equal("Здравствуйте! Хочу забрать питомца: Барсик.", card.AdoptionInquiry.Message);
        Assert.Contains("77001112233", card.AdoptionInquiry.WhatsAppUrl);
        Assert.Contains(Uri.EscapeDataString("Барсик"), card.AdoptionInquiry.WhatsAppUrl);

        var shelter = await app.CreateClient().GetFromJsonAsync<ShelterResponse>("/api/v1/shelter", Json);
        Assert.Equal("Kaspi 123", shelter!.HelpRequisites);
        Assert.Equal("Знакомство обязательно.", shelter.AdoptionRules);
        Assert.Equal("Корм", shelter.Needs[0].Title);
    }

    [Fact]
    public async Task Archived_pet_is_hidden_from_public_and_admin_can_edit_content()
    {
        await using var app = NewApp();
        var admin = AdminClient(app);
        var created = await CreatePet(admin, "Барсик", "cat", "male", 14, "medium", "lookingForHome");
        var archive = await admin.PostAsync($"/api/v1/admin/pets/{created.Id}/archive", null);
        Assert.Equal(HttpStatusCode.OK, archive.StatusCode);

        var publicList = await app.CreateClient().GetFromJsonAsync<List<PetListItemResponse>>("/api/v1/pets", Json);
        var publicCard = await app.CreateClient().GetAsync($"/api/v1/pets/{created.Id}");
        var adminCard = await admin.GetAsync($"/api/v1/admin/pets/{created.Id}");

        var found = await app.CreateClient().GetFromJsonAsync<List<PetListItemResponse>>("/api/v1/pets/found", Json);
        Assert.Empty(publicList!);
        Assert.Equal(HttpStatusCode.OK, publicCard.StatusCode);
        Assert.NotNull(found);
        Assert.Single(found);
        Assert.Equal(HttpStatusCode.OK, adminCard.StatusCode);

        var updated = await admin.PutAsJsonAsync($"/api/v1/admin/pets/{created.Id}", new
        {
            name = "Барсик",
            species = "cat",
            sex = "male",
            ageMonths = 20,
            size = "medium",
            character = "спокойный",
            health = "здоров",
            story = "Новая история",
            status = "foundHome"
        });
        var card = await updated.Content.ReadFromJsonAsync<PetCardResponse>(Json);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("нашёл дом", card!.StatusLabel);
        Assert.True(card.IsArchived);
        Assert.Equal("Новая история", card.Story);
    }

    [Fact]
    public async Task Catalog_filters_coat_color_and_name_only_create_is_allowed()
    {
        await using var app = NewApp();
        var admin = AdminClient(app);
        var named = await admin.PostAsJsonAsync("/api/v1/admin/pets", new { name = "Буся", coatColor = "ginger", sterilized = "yes" });
        var created = await named.Content.ReadFromJsonAsync<PetCardResponse>(Json);
        await CreatePet(admin, "Шарик", "dog", "male", 14, "medium", "lookingForHome");

        var filtered = await app.CreateClient().GetFromJsonAsync<List<PetListItemResponse>>("/api/v1/pets?coatColor=рыжий", Json);
        var card = await app.CreateClient().GetFromJsonAsync<PetCardResponse>($"/api/v1/pets/{created!.Id}", Json);

        Assert.Equal(HttpStatusCode.Created, named.StatusCode);
        Assert.Equal("Буся", created.Name);
        Assert.Equal("рыжий", created.CoatColorLabel);
        Assert.Equal("да", created.HealthProfile.SterilizedLabel);
        Assert.NotNull(filtered);
        Assert.Single(filtered);
        Assert.Equal("Буся", filtered[0].Name);
        Assert.Equal("да", card!.HealthProfile.SterilizedLabel);
    }

    [Fact]
    public async Task Birth_date_and_approximate_age_are_shown_on_the_public_card()
    {
        await using var app = NewApp();
        var admin = AdminClient(app);
        var birthDate = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-2);
        var created = await admin.PostAsJsonAsync("/api/v1/admin/pets", new
        {
            name = "Буся",
            species = "cat",
            sex = "female",
            birthDate,
            ageApproximate = true,
            size = "small",
            status = "lookingForHome"
        });
        var card = await created.Content.ReadFromJsonAsync<PetCardResponse>(Json);
        var publicCard = await app.CreateClient().GetFromJsonAsync<PetCardResponse>($"/api/v1/pets/{card!.Id}", Json);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(birthDate, publicCard!.BirthDate);
        Assert.True(publicCard.AgeApproximate);
        Assert.Equal(24, publicCard.AgeMonths);
        Assert.Equal("примерно 2 года", publicCard.AgeLabel);
    }

    [Fact]
    public async Task Admin_can_delete_a_pet_card()
    {
        await using var app = NewApp();
        var admin = AdminClient(app);
        var created = await CreatePet(admin, "Буся", "cat", "female", 10, "small", "lookingForHome");
        var deleted = await admin.DeleteAsync($"/api/v1/admin/pets/{created.Id}");
        var missing = await admin.GetAsync($"/api/v1/admin/pets/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Public_reads_need_no_login_and_admin_writes_need_admin_token()
    {
        await using var app = NewApp();
        var anonymous = app.CreateClient();
        var shelter = await anonymous.GetAsync("/api/v1/shelter");
        var denied = await anonymous.PostAsJsonAsync("/api/v1/admin/pets", new { name = "Барсик" });
        var wrongRole = app.CreateClient();
        wrongRole.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token("Guest"));
        var forbidden = await wrongRole.PutAsJsonAsync("/api/v1/admin/shelter", new { name = "Приют" });

        Assert.Equal(HttpStatusCode.OK, shelter.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task Unauthenticated_edit_requests_are_rejected_and_admin_can_replace_photos()
    {
        await using var app = NewApp();
        var admin = AdminClient(app);
        var created = await CreatePet(admin, "Буся", "cat", "female", 10, "small", "lookingForHome");
        var anonymous = app.CreateClient();
        var photoId = Guid.NewGuid();

        var putPet = await anonymous.PutAsJsonAsync($"/api/v1/admin/pets/{created.Id}", new { name = "Буся" });
        var putPhotos = await anonymous.PutAsJsonAsync($"/api/v1/admin/pets/{created.Id}/photos", new[] { new { photoId, sortOrder = 0, isCover = true } });
        var archive = await anonymous.PostAsync($"/api/v1/admin/pets/{created.Id}/archive", null);
        var restore = await anonymous.PostAsync($"/api/v1/admin/pets/{created.Id}/restore", null);
        var delete = await anonymous.DeleteAsync($"/api/v1/admin/pets/{created.Id}");
        var adminList = await anonymous.GetAsync("/api/v1/admin/pets");
        var publicCard = await anonymous.GetAsync($"/api/v1/pets/{created.Id}");

        Assert.Equal(HttpStatusCode.Unauthorized, putPet.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, putPhotos.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, archive.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, restore.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, delete.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, adminList.StatusCode);
        Assert.Equal(HttpStatusCode.OK, publicCard.StatusCode);

        var saved = await admin.PutAsJsonAsync(
            $"/api/v1/admin/pets/{created.Id}/photos",
            new[] { new { photoId, sortOrder = 0, isCover = true } });
        var card = await saved.Content.ReadFromJsonAsync<PetCardResponse>(Json);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(photoId, card!.Photos[0].PhotoId);

        var cleared = await admin.PutAsJsonAsync($"/api/v1/admin/pets/{created.Id}/photos", Array.Empty<object>());
        var clearedCard = await cleared.Content.ReadFromJsonAsync<PetCardResponse>(Json);
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Empty(clearedCard!.Photos);
    }

    private static async Task<PetCardResponse> CreatePet(
        HttpClient client,
        string name,
        string species,
        string sex,
        int ageMonths,
        string size,
        string status)
    {
        var response = await client.PostAsJsonAsync("/api/v1/admin/pets", new
        {
            name,
            species,
            sex,
            ageMonths,
            size,
            character = "добрый",
            health = "здоров",
            story = "История",
            status
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<PetCardResponse>(Json))!;
    }

    private static HttpClient AdminClient(HopeFactory app)
    {
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token("Admin"));
        return client;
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

    private static HopeFactory NewApp() => new();

    private sealed class HopeFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = Guid.NewGuid().ToString("N");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            Environment.SetEnvironmentVariable("Database__UseInMemory", "true");
            Environment.SetEnvironmentVariable("Database__InMemoryName", _databaseName);
            Environment.SetEnvironmentVariable("Jwt__Issuer", "hope-test");
            Environment.SetEnvironmentVariable("Jwt__Audience", "hope-test");
            Environment.SetEnvironmentVariable("Jwt__SecretKey", Secret);
        }
    }
}
