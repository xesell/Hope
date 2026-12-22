using Hope.Core.Api.Domain;

namespace Hope.Core.Api.Contracts;

public sealed class PhotoRefWrite
{
    public Guid PhotoId { get; set; }

    public int SortOrder { get; set; }

    public bool IsCover { get; set; }
}

public sealed class PetWrite
{
    public string? Name { get; set; }

    public string? Species { get; set; }

    public string? Sex { get; set; }

    public int? AgeMonths { get; set; }

    public string? AgeLabel { get; set; }

    public DateOnly? BirthDate { get; set; }

    public bool? AgeApproximate { get; set; }

    public string? Size { get; set; }

    public string? CoatColor { get; set; }

    public string? Breed { get; set; }

    public string? Character { get; set; }

    public string? Health { get; set; }

    public string? Diseases { get; set; }

    public string? Sterilized { get; set; }

    public string? Vaccinated { get; set; }

    public string? Dewormed { get; set; }

    public string? ParasiteTreated { get; set; }

    public string? Microchipped { get; set; }

    public string? MicrochipNumber { get; set; }

    public string? SpecialNeeds { get; set; }

    public string? SpecialNeedsDetails { get; set; }

    public string? HouseTrained { get; set; }

    public string? Children { get; set; }

    public string? OtherAnimals { get; set; }

    public string? GoodWithCats { get; set; }

    public string? GoodWithDogs { get; set; }

    public string? EnergyLevel { get; set; }

    public string? Story { get; set; }

    public string? Status { get; set; }

    public List<PhotoRefWrite>? Photos { get; set; }
}

public sealed class PhotoRefResponse
{
    public Guid PhotoId { get; set; }

    public int SortOrder { get; set; }

    public bool IsCover { get; set; }
}

public sealed class CompatibilityResponse
{
    public Compatibility Children { get; set; }

    public string ChildrenLabel { get; set; } = "";

    public Compatibility OtherAnimals { get; set; }

    public string OtherAnimalsLabel { get; set; } = "";

    public Compatibility GoodWithCats { get; set; }

    public string GoodWithCatsLabel { get; set; } = "";

    public Compatibility GoodWithDogs { get; set; }

    public string GoodWithDogsLabel { get; set; } = "";

    public Compatibility HouseTrained { get; set; }

    public string HouseTrainedLabel { get; set; } = "";
}

public sealed class HealthProfileResponse
{
    public Compatibility Sterilized { get; set; }

    public string SterilizedLabel { get; set; } = "";

    public Compatibility Vaccinated { get; set; }

    public string VaccinatedLabel { get; set; } = "";

    public Compatibility Dewormed { get; set; }

    public string DewormedLabel { get; set; } = "";

    public Compatibility ParasiteTreated { get; set; }

    public string ParasiteTreatedLabel { get; set; } = "";

    public Compatibility Microchipped { get; set; }

    public string MicrochippedLabel { get; set; } = "";

    public string MicrochipNumber { get; set; } = "";

    public Compatibility SpecialNeeds { get; set; }

    public string SpecialNeedsLabel { get; set; } = "";

    public string SpecialNeedsDetails { get; set; } = "";

    public string Diseases { get; set; } = "";

    public string Health { get; set; } = "";
}

public sealed class AdoptionInquiryResponse
{
    public string Message { get; set; } = "";

    public string? WhatsAppUrl { get; set; }
}

public class PetListItemResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public PetSpecies Species { get; set; }

    public string SpeciesLabel { get; set; } = "";

    public PetSex Sex { get; set; }

    public string SexLabel { get; set; } = "";

    public int AgeMonths { get; set; }

    public string AgeLabel { get; set; } = "";

    public DateOnly? BirthDate { get; set; }

    public bool AgeApproximate { get; set; }

    public PetAgeGroup AgeGroup { get; set; }

    public string AgeGroupLabel { get; set; } = "";

    public PetSize Size { get; set; }

    public string SizeLabel { get; set; } = "";

    public PetCoatColor CoatColor { get; set; }

    public string CoatColorLabel { get; set; } = "";

    public string Breed { get; set; } = "";

    public PetStatus Status { get; set; }

    public string StatusLabel { get; set; } = "";

    public Guid? CoverPhotoId { get; set; }

    public bool IsArchived { get; set; }
}

public sealed class PetCardResponse : PetListItemResponse
{
    public string Character { get; set; } = "";

    public string Health { get; set; } = "";

    public string Story { get; set; } = "";

    public PetEnergy EnergyLevel { get; set; }

    public string EnergyLevelLabel { get; set; } = "";

    public CompatibilityResponse Compatibility { get; set; } = new();

    public HealthProfileResponse HealthProfile { get; set; } = new();

    public List<PhotoRefResponse> Photos { get; set; } = [];

    public AdoptionInquiryResponse AdoptionInquiry { get; set; } = new();
}

public sealed class NeedWrite
{
    public Guid? Id { get; set; }

    public string? Title { get; set; }

    public string? Details { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }
}

public sealed class ShelterWrite
{
    public string? Name { get; set; }

    public string? About { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public string? WhatsAppPhone { get; set; }

    public string? AdoptionRules { get; set; }

    public string? HelpRequisites { get; set; }

    public List<NeedWrite>? Needs { get; set; }
}

public sealed class NeedResponse
{
    public Guid Id { get; set; }

    public string Title { get; set; } = "";

    public string Details { get; set; } = "";

    public bool IsActive { get; set; }

    public int SortOrder { get; set; }
}

public sealed class ShelterResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public string About { get; set; } = "";

    public string Phone { get; set; } = "";

    public string Email { get; set; } = "";

    public string Address { get; set; } = "";

    public string WhatsAppPhone { get; set; } = "";

    public string AdoptionRules { get; set; } = "";

    public string HelpRequisites { get; set; } = "";

    public List<NeedResponse> Needs { get; set; } = [];
}
