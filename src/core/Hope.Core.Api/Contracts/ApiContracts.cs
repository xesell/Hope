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

    public string? Size { get; set; }

    public string? Character { get; set; }

    public string? Health { get; set; }

    public string? Children { get; set; }

    public string? OtherAnimals { get; set; }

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

    public PetAgeGroup AgeGroup { get; set; }

    public string AgeGroupLabel { get; set; } = "";

    public PetSize Size { get; set; }

    public string SizeLabel { get; set; } = "";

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

    public CompatibilityResponse Compatibility { get; set; } = new();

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
