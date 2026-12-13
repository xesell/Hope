using Hope.Core.Api.Contracts;
using Hope.Core.Api.Data;
using Hope.Core.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hope.Core.Api.Services;

public sealed class ApiResult<T>
{
    public int Status { get; init; }

    public T? Body { get; init; }

    public ValidationProblemDetails? Problem { get; init; }

    public static ApiResult<T> Ok(T body) => new() { Status = StatusCodes.Status200OK, Body = body };

    public static ApiResult<T> Created(T body) => new() { Status = StatusCodes.Status201Created, Body = body };

    public static ApiResult<T> NotFound() => new() { Status = StatusCodes.Status404NotFound };

    public static ApiResult<T> Invalid(Dictionary<string, string[]> errors) => new()
    {
        Status = StatusCodes.Status400BadRequest,
        Problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Проверьте поля"
        }
    };

    public IActionResult ToResult(string? createdPath = null)
    {
        if (Status == StatusCodes.Status201Created)
        {
            return new CreatedResult(createdPath ?? "/", Body);
        }

        if (Status == StatusCodes.Status200OK)
        {
            return new OkObjectResult(Body);
        }

        if (Status == StatusCodes.Status400BadRequest)
        {
            return new BadRequestObjectResult(Problem);
        }

        return new NotFoundObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Не найдено"
        });
    }
}

public sealed record PetQuery(
    PetSpecies? Species,
    PetSex? Sex,
    PetAgeGroup? AgeGroup,
    PetSize? Size,
    PetStatus? Status);

public sealed class PetService(CoreDbContext db)
{
    public async Task<IReadOnlyList<PetListItemResponse>> SearchAsync(
        PetQuery query,
        bool includeArchived,
        CancellationToken cancellationToken)
    {
        var pets = db.Pets.AsNoTracking().Include(x => x.Photos).AsQueryable();
        if (!includeArchived)
        {
            pets = pets.Where(x => !x.IsArchived);
        }

        if (query.Species is { } species)
        {
            pets = pets.Where(x => x.Species == species);
        }

        if (query.Sex is { } sex)
        {
            pets = pets.Where(x => x.Sex == sex);
        }

        if (query.Size is { } size)
        {
            pets = pets.Where(x => x.Size == size);
        }

        if (query.Status is { } status)
        {
            pets = pets.Where(x => x.Status == status);
        }

        if (query.AgeGroup is { } ageGroup)
        {
            pets = ageGroup switch
            {
                PetAgeGroup.Baby => pets.Where(x => x.AgeMonths < AgeGroups.YoungFromMonths),
                PetAgeGroup.Young => pets.Where(x =>
                    x.AgeMonths >= AgeGroups.YoungFromMonths && x.AgeMonths < AgeGroups.AdultFromMonths),
                PetAgeGroup.Adult => pets.Where(x =>
                    x.AgeMonths >= AgeGroups.AdultFromMonths && x.AgeMonths < AgeGroups.SeniorFromMonths),
                _ => pets.Where(x => x.AgeMonths >= AgeGroups.SeniorFromMonths)
            };
        }

        var list = await pets.OrderBy(x => x.Name).ToListAsync(cancellationToken);
        return list.Select(PetMapper.ToListItem).ToList();
    }

    public async Task<ApiResult<PetCardResponse>> GetAsync(
        Guid id,
        bool includeArchived,
        CancellationToken cancellationToken)
    {
        var pet = await db.Pets.AsNoTracking()
            .Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (pet is null || (!includeArchived && pet.IsArchived))
        {
            return ApiResult<PetCardResponse>.NotFound();
        }

        var phone = await db.ShelterProfiles.AsNoTracking()
            .Select(x => x.WhatsAppPhone)
            .FirstOrDefaultAsync(cancellationToken);
        return ApiResult<PetCardResponse>.Ok(PetMapper.ToCard(pet, phone));
    }

    public async Task<ApiResult<PetCardResponse>> CreateAsync(PetWrite request, CancellationToken cancellationToken)
    {
        if (!PetMapper.TryBind(request, out var bound, out var errors))
        {
            return ApiResult<PetCardResponse>.Invalid(errors);
        }

        var now = DateTimeOffset.UtcNow;
        var pet = new Pet
        {
            Id = Guid.NewGuid(),
            CreatedAt = now,
            UpdatedAt = now
        };
        PetMapper.Apply(pet, bound);
        PetMapper.ReplacePhotos(pet, bound.Photos);
        db.Pets.Add(pet);
        await db.SaveChangesAsync(cancellationToken);
        return ApiResult<PetCardResponse>.Created(await CardAsync(pet.Id, cancellationToken));
    }

    public async Task<ApiResult<PetCardResponse>> UpdateAsync(
        Guid id,
        PetWrite request,
        CancellationToken cancellationToken)
    {
        var pet = await db.Pets.Include(x => x.Photos).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (pet is null)
        {
            return ApiResult<PetCardResponse>.NotFound();
        }

        if (!PetMapper.TryBind(request, out var bound, out var errors))
        {
            return ApiResult<PetCardResponse>.Invalid(errors);
        }

        var archived = pet.IsArchived;
        var createdAt = pet.CreatedAt;
        PetMapper.Apply(pet, bound);
        if (bound.Photos is not null)
        {
            db.PetPhotos.RemoveRange(pet.Photos);
            pet.Photos.Clear();
            PetMapper.ReplacePhotos(pet, bound.Photos);
        }

        pet.IsArchived = archived;
        pet.CreatedAt = createdAt;
        pet.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return ApiResult<PetCardResponse>.Ok(await CardAsync(pet.Id, cancellationToken));
    }

    public async Task<ApiResult<PetCardResponse>> SetArchivedAsync(
        Guid id,
        bool archived,
        CancellationToken cancellationToken)
    {
        var pet = await db.Pets.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (pet is null)
        {
            return ApiResult<PetCardResponse>.NotFound();
        }

        pet.IsArchived = archived;
        pet.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return ApiResult<PetCardResponse>.Ok(await CardAsync(pet.Id, cancellationToken));
    }

    public async Task<ApiResult<PetCardResponse>> SetPhotosAsync(
        Guid id,
        List<PhotoRefWrite>? photos,
        CancellationToken cancellationToken)
    {
        var pet = await db.Pets.Include(x => x.Photos).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (pet is null)
        {
            return ApiResult<PetCardResponse>.NotFound();
        }

        if (!PetMapper.TryPhotos(photos, out var normalized, out var errors))
        {
            return ApiResult<PetCardResponse>.Invalid(errors);
        }

        db.PetPhotos.RemoveRange(pet.Photos);
        pet.Photos.Clear();
        PetMapper.ReplacePhotos(pet, normalized ?? []);

        pet.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return ApiResult<PetCardResponse>.Ok(await CardAsync(pet.Id, cancellationToken));
    }

    private async Task<PetCardResponse> CardAsync(Guid id, CancellationToken cancellationToken)
    {
        var pet = await db.Pets.AsNoTracking().Include(x => x.Photos).FirstAsync(x => x.Id == id, cancellationToken);
        var phone = await db.ShelterProfiles.AsNoTracking()
            .Select(x => x.WhatsAppPhone)
            .FirstOrDefaultAsync(cancellationToken);
        return PetMapper.ToCard(pet, phone);
    }
}

public sealed class ShelterService(CoreDbContext db)
{
    public async Task<ShelterResponse> GetAsync(bool activeNeedsOnly, CancellationToken cancellationToken)
    {
        var profile = await db.ShelterProfiles.AsNoTracking()
            .Include(x => x.Needs)
            .SingleAsync(cancellationToken);
        return ShelterMapper.ToResponse(profile, activeNeedsOnly);
    }

    public async Task<ApiResult<ShelterResponse>> UpdateAsync(ShelterWrite request, CancellationToken cancellationToken)
    {
        if (!ShelterMapper.TryBind(request, out var bound, out var errors))
        {
            return ApiResult<ShelterResponse>.Invalid(errors);
        }

        var profile = await db.ShelterProfiles.Include(x => x.Needs).SingleAsync(cancellationToken);
        profile.Name = bound.Name;
        profile.About = bound.About;
        profile.Phone = bound.Phone;
        profile.Email = bound.Email;
        profile.Address = bound.Address;
        profile.WhatsAppPhone = bound.WhatsAppPhone;
        profile.AdoptionRules = bound.AdoptionRules;
        profile.HelpRequisites = bound.HelpRequisites;
        var existingNeeds = profile.Needs.ToList();
        db.ShelterNeeds.RemoveRange(existingNeeds);
        profile.Needs.Clear();
        await db.SaveChangesAsync(cancellationToken);
        foreach (var need in bound.Needs)
        {
            need.ShelterProfileId = profile.Id;
            db.ShelterNeeds.Add(need);
        }

        await db.SaveChangesAsync(cancellationToken);
        return ApiResult<ShelterResponse>.Ok(await GetAsync(false, cancellationToken));
    }
}

file static class PetMapper
{
    public static PetListItemResponse ToListItem(Pet pet)
    {
        var group = AgeGroups.FromMonths(pet.AgeMonths);
        var cover = pet.Photos.OrderBy(x => x.SortOrder).FirstOrDefault(x => x.IsCover)?.PhotoId
            ?? pet.Photos.OrderBy(x => x.SortOrder).FirstOrDefault()?.PhotoId;
        return new PetListItemResponse
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            SpeciesLabel = CatalogText.SpeciesLabel(pet.Species),
            Sex = pet.Sex,
            SexLabel = CatalogText.SexLabel(pet.Sex),
            AgeMonths = pet.AgeMonths,
            AgeLabel = string.IsNullOrWhiteSpace(pet.AgeLabel) ? $"{pet.AgeMonths} мес." : pet.AgeLabel,
            AgeGroup = group,
            AgeGroupLabel = AgeGroups.Label(group),
            Size = pet.Size,
            SizeLabel = CatalogText.SizeLabel(pet.Size),
            Status = pet.Status,
            StatusLabel = CatalogText.StatusLabel(pet.Status),
            CoverPhotoId = cover,
            IsArchived = pet.IsArchived
        };
    }

    public static PetCardResponse ToCard(Pet pet, string? whatsAppPhone)
    {
        var list = ToListItem(pet);
        var message = CatalogText.AdoptionMessage(pet.Name);
        return new PetCardResponse
        {
            Id = list.Id,
            Name = list.Name,
            Species = list.Species,
            SpeciesLabel = list.SpeciesLabel,
            Sex = list.Sex,
            SexLabel = list.SexLabel,
            AgeMonths = list.AgeMonths,
            AgeLabel = list.AgeLabel,
            AgeGroup = list.AgeGroup,
            AgeGroupLabel = list.AgeGroupLabel,
            Size = list.Size,
            SizeLabel = list.SizeLabel,
            Status = list.Status,
            StatusLabel = list.StatusLabel,
            CoverPhotoId = list.CoverPhotoId,
            IsArchived = list.IsArchived,
            Character = pet.Character,
            Health = pet.Health,
            Story = pet.Story,
            Compatibility = new CompatibilityResponse
            {
                Children = pet.Children,
                ChildrenLabel = CatalogText.CompatibilityLabel(pet.Children),
                OtherAnimals = pet.OtherAnimals,
                OtherAnimalsLabel = CatalogText.CompatibilityLabel(pet.OtherAnimals)
            },
            Photos = pet.Photos
                .OrderBy(x => x.SortOrder)
                .Select(x => new PhotoRefResponse
                {
                    PhotoId = x.PhotoId,
                    SortOrder = x.SortOrder,
                    IsCover = x.IsCover
                })
                .ToList(),
            AdoptionInquiry = new AdoptionInquiryResponse
            {
                Message = message,
                WhatsAppUrl = CatalogText.WhatsAppUrl(whatsAppPhone, message)
            }
        };
    }

    public static bool TryBind(PetWrite request, out BoundPet bound, out Dictionary<string, string[]> errors)
    {
        errors = [];
        bound = null!;
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 80)
        {
            errors["name"] = ["Укажите кличку, не длиннее 80 символов."];
        }

        if (!CatalogText.TrySpecies(request.Species, out var species))
        {
            errors["species"] = ["Укажите вид: cat, dog или other."];
        }

        if (!CatalogText.TrySex(request.Sex, out var sex))
        {
            errors["sex"] = ["Укажите пол: male, female или unknown."];
        }

        if (request.AgeMonths is null or < 0 or > 360)
        {
            errors["ageMonths"] = ["Возраст указывается в месяцах от 0 до 360."];
        }

        if (!string.IsNullOrWhiteSpace(request.AgeLabel) && request.AgeLabel.Trim().Length > 80)
        {
            errors["ageLabel"] = ["Подпись возраста не длиннее 80 символов."];
        }

        if (!CatalogText.TrySize(request.Size, out var size))
        {
            errors["size"] = ["Укажите размер: small, medium или large."];
        }

        if ((request.Character ?? "").Trim().Length > 2000)
        {
            errors["character"] = ["Характер не длиннее 2000 символов."];
        }

        if ((request.Health ?? "").Trim().Length > 2000)
        {
            errors["health"] = ["Здоровье не длиннее 2000 символов."];
        }

        if ((request.Story ?? "").Trim().Length > 8000)
        {
            errors["story"] = ["История не длиннее 8000 символов."];
        }

        if (!CatalogText.TryStatus(request.Status, out var status))
        {
            errors["status"] = ["Укажите статус: lookingForHome, reserved или foundHome."];
        }

        if (!CatalogText.TryCompatibility(request.Children, out var children))
        {
            errors["children"] = ["Совместимость с детьми: yes, no или unknown."];
        }

        if (!CatalogText.TryCompatibility(request.OtherAnimals, out var otherAnimals))
        {
            errors["otherAnimals"] = ["Совместимость с другими животными: yes, no или unknown."];
        }

        List<PetPhotoRef>? photos = null;
        if (request.Photos is not null && !TryPhotos(request.Photos, out photos, out var photoErrors))
        {
            foreach (var pair in photoErrors)
            {
                errors[pair.Key] = pair.Value;
            }
        }

        if (errors.Count > 0)
        {
            return false;
        }

        bound = new BoundPet(
            request.Name!.Trim(),
            species,
            sex,
            request.AgeMonths!.Value,
            (request.AgeLabel ?? "").Trim(),
            size,
            (request.Character ?? "").Trim(),
            (request.Health ?? "").Trim(),
            children,
            otherAnimals,
            (request.Story ?? "").Trim(),
            status,
            photos);
        return true;
    }

    public static bool TryPhotos(
        List<PhotoRefWrite>? photos,
        out List<PetPhotoRef>? normalized,
        out Dictionary<string, string[]> errors)
    {
        errors = [];
        normalized = [];
        var source = photos ?? [];
        if (source.Any(x => x.PhotoId == Guid.Empty))
        {
            errors["photos"] = ["У каждой фотографии должен быть photoId из сервиса фотографий."];
            return false;
        }

        if (source.Select(x => x.PhotoId).Distinct().Count() != source.Count)
        {
            errors["photos"] = ["Одна фотография не может быть указана дважды."];
            return false;
        }

        var ordered = source.OrderBy(x => x.SortOrder).ThenBy(x => x.PhotoId).ToList();
        var coverIndex = ordered.FindIndex(x => x.IsCover);
        if (coverIndex < 0 && ordered.Count > 0)
        {
            coverIndex = 0;
        }

        normalized = ordered.Select((photo, index) => new PetPhotoRef
        {
            Id = Guid.NewGuid(),
            PhotoId = photo.PhotoId,
            SortOrder = photo.SortOrder,
            IsCover = index == coverIndex
        }).ToList();
        return true;
    }

    public static void Apply(Pet pet, BoundPet bound)
    {
        pet.Name = bound.Name;
        pet.Species = bound.Species;
        pet.Sex = bound.Sex;
        pet.AgeMonths = bound.AgeMonths;
        pet.AgeLabel = bound.AgeLabel;
        pet.Size = bound.Size;
        pet.Character = bound.Character;
        pet.Health = bound.Health;
        pet.Children = bound.Children;
        pet.OtherAnimals = bound.OtherAnimals;
        pet.Story = bound.Story;
        pet.Status = bound.Status;
    }

    public static void ReplacePhotos(Pet pet, List<PetPhotoRef>? photos)
    {
        if (photos is null)
        {
            return;
        }

        foreach (var photo in photos)
        {
            photo.PetId = pet.Id;
            pet.Photos.Add(photo);
        }
    }
}

file sealed record BoundPet(
    string Name,
    PetSpecies Species,
    PetSex Sex,
    int AgeMonths,
    string AgeLabel,
    PetSize Size,
    string Character,
    string Health,
    Compatibility Children,
    Compatibility OtherAnimals,
    string Story,
    PetStatus Status,
    List<PetPhotoRef>? Photos);

file static class ShelterMapper
{
    public static ShelterResponse ToResponse(ShelterProfile profile, bool activeNeedsOnly)
    {
        var needs = profile.Needs.AsEnumerable();
        if (activeNeedsOnly)
        {
            needs = needs.Where(x => x.IsActive);
        }

        return new ShelterResponse
        {
            Id = profile.Id,
            Name = profile.Name,
            About = profile.About,
            Phone = profile.Phone,
            Email = profile.Email,
            Address = profile.Address,
            WhatsAppPhone = profile.WhatsAppPhone,
            AdoptionRules = profile.AdoptionRules,
            HelpRequisites = profile.HelpRequisites,
            Needs = needs
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Title)
                .Select(x => new NeedResponse
                {
                    Id = x.Id,
                    Title = x.Title,
                    Details = x.Details,
                    IsActive = x.IsActive,
                    SortOrder = x.SortOrder
                })
                .ToList()
        };
    }

    public static bool TryBind(ShelterWrite request, out BoundShelter bound, out Dictionary<string, string[]> errors)
    {
        errors = [];
        bound = null!;
        var name = (request.Name ?? "").Trim();
        if (name.Length is 0 or > 120)
        {
            errors["name"] = ["Укажите название приюта, не длиннее 120 символов."];
        }

        var about = (request.About ?? "").Trim();
        var rules = (request.AdoptionRules ?? "").Trim();
        var requisites = (request.HelpRequisites ?? "").Trim();
        var email = (request.Email ?? "").Trim();
        if (about.Length > 8000)
        {
            errors["about"] = ["Текст «О приюте» не длиннее 8000 символов."];
        }

        if (rules.Length > 8000)
        {
            errors["adoptionRules"] = ["Правила пристройства не длиннее 8000 символов."];
        }

        if (requisites.Length > 4000)
        {
            errors["helpRequisites"] = ["Реквизиты не длиннее 4000 символов."];
        }

        if (((request.Phone ?? "").Trim().Length > 40) || ((request.WhatsAppPhone ?? "").Trim().Length > 40))
        {
            errors["phone"] = ["Телефон не длиннее 40 символов."];
        }

        if (email.Length > 200 || (email.Length > 0 && !email.Contains('@')))
        {
            errors["email"] = ["Укажите корректный email или оставьте поле пустым."];
        }

        if ((request.Address ?? "").Trim().Length > 300)
        {
            errors["address"] = ["Адрес не длиннее 300 символов."];
        }

        var needs = new List<ShelterNeed>();
        foreach (var need in request.Needs ?? [])
        {
            var title = (need.Title ?? "").Trim();
            if (title.Length is 0 or > 160)
            {
                errors["needs"] = ["У каждой потребности должно быть название не длиннее 160 символов."];
                break;
            }

            if ((need.Details ?? "").Trim().Length > 2000)
            {
                errors["needs"] = ["Описание потребности не длиннее 2000 символов."];
                break;
            }

            needs.Add(new ShelterNeed
            {
                Id = need.Id is null || need.Id == Guid.Empty ? Guid.NewGuid() : need.Id.Value,
                Title = title,
                Details = (need.Details ?? "").Trim(),
                IsActive = need.IsActive,
                SortOrder = need.SortOrder
            });
        }

        if (errors.Count > 0)
        {
            return false;
        }

        bound = new BoundShelter(
            name,
            about,
            (request.Phone ?? "").Trim(),
            email,
            (request.Address ?? "").Trim(),
            (request.WhatsAppPhone ?? "").Trim(),
            rules,
            requisites,
            needs);
        return true;
    }
}

file sealed record BoundShelter(
    string Name,
    string About,
    string Phone,
    string Email,
    string Address,
    string WhatsAppPhone,
    string AdoptionRules,
    string HelpRequisites,
    List<ShelterNeed> Needs);
