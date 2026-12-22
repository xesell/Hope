using Hope.Core.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hope.Core.Api.Data;

public static class CoreSchema
{
    public static async Task EnsurePetColumnsAsync(CoreDbContext db, CancellationToken cancellationToken = default)
    {
        if (db.Database.IsInMemory())
        {
            return;
        }

        await db.Database.ExecuteSqlRawAsync(
            """
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "CoatColor" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "Breed" character varying(80) NOT NULL DEFAULT '';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "Diseases" character varying(2000) NOT NULL DEFAULT '';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "Sterilized" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "Vaccinated" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "Dewormed" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "ParasiteTreated" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "Microchipped" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "MicrochipNumber" character varying(40) NOT NULL DEFAULT '';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "SpecialNeeds" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "SpecialNeedsDetails" character varying(2000) NOT NULL DEFAULT '';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "HouseTrained" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "GoodWithCats" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "GoodWithDogs" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "EnergyLevel" character varying(32) NOT NULL DEFAULT 'Unknown';
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "BirthDate" date NULL;
            ALTER TABLE core.pets ADD COLUMN IF NOT EXISTS "AgeApproximate" boolean NOT NULL DEFAULT false;
            CREATE INDEX IF NOT EXISTS "IX_pets_CoatColor" ON core.pets ("CoatColor");
            """,
            cancellationToken);
    }
}

public static class PetSeed
{
    public static async Task EnsureAsync(CoreDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Pets.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        db.Pets.AddRange(
            Demo(
                Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1"),
                "Лайма",
                PetSpecies.Dog,
                PetSex.Female,
                24,
                "2 года",
                PetSize.Medium,
                PetCoatColor.Brown,
                "метис",
                "Добрая, активная",
                "Стерилизована, привита.",
                Compatibility.Yes,
                Compatibility.Yes,
                "Лайма ждёт человека, с которым можно гулять и жить рядом.",
                now),
            Demo(
                Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2"),
                "Рыжик",
                PetSpecies.Cat,
                PetSex.Male,
                12,
                "1 год",
                PetSize.Small,
                PetCoatColor.Ginger,
                "домашний",
                "Ласковый, общительный",
                "Кастрирован, привит.",
                Compatibility.Yes,
                Compatibility.Unknown,
                "Рыжик любит внимание и быстро привыкает к новому дому.",
                now),
            Demo(
                Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa3"),
                "Тим",
                PetSpecies.Dog,
                PetSex.Male,
                36,
                "3 года",
                PetSize.Large,
                PetCoatColor.Black,
                "метис",
                "Спокойный, дружелюбный",
                "Кастрирован, обработан от паразитов.",
                Compatibility.Yes,
                Compatibility.Yes,
                "Тим ищет спокойную семью и хорошо ладит с людьми.",
                now),
            Demo(
                Guid.Parse("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa4"),
                "Марго",
                PetSpecies.Cat,
                PetSex.Female,
                8,
                "8 месяцев",
                PetSize.Small,
                PetCoatColor.Spotted,
                "домашняя",
                "Игривая, нежная",
                "Стерилизована, привита.",
                Compatibility.Unknown,
                Compatibility.Yes,
                "Марго молодая и любопытная, ей нужен дом, где с ней будут играть.",
                now));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Pet Demo(
        Guid id,
        string name,
        PetSpecies species,
        PetSex sex,
        int ageMonths,
        string ageLabel,
        PetSize size,
        PetCoatColor coat,
        string breed,
        string character,
        string health,
        Compatibility sterilized,
        Compatibility vaccinated,
        string story,
        DateTimeOffset now) => new()
    {
        Id = id,
        Name = name,
        Species = species,
        Sex = sex,
        AgeMonths = ageMonths,
        AgeLabel = ageLabel,
        Size = size,
        CoatColor = coat,
        Breed = breed,
        Character = character,
        Health = health,
        Sterilized = sterilized,
        Vaccinated = vaccinated,
        Dewormed = Compatibility.Yes,
        ParasiteTreated = Compatibility.Yes,
        Children = Compatibility.Unknown,
        OtherAnimals = Compatibility.Unknown,
        GoodWithCats = Compatibility.Unknown,
        GoodWithDogs = Compatibility.Unknown,
        HouseTrained = Compatibility.Unknown,
        SpecialNeeds = Compatibility.No,
        EnergyLevel = PetEnergy.Medium,
        Story = story,
        Status = PetStatus.LookingForHome,
        CreatedAt = now,
        UpdatedAt = now
    };
}
