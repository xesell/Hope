using Hope.Core.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hope.Core.Api.Data;

public sealed class Pet
{
    public Guid Id { get; set; }

    public string Name { get; set; } = "";

    public PetSpecies Species { get; set; }

    public PetSex Sex { get; set; }

    public int AgeMonths { get; set; }

    public string AgeLabel { get; set; } = "";

    public PetSize Size { get; set; }

    public string Character { get; set; } = "";

    public string Health { get; set; } = "";

    public Compatibility Children { get; set; }

    public Compatibility OtherAnimals { get; set; }

    public string Story { get; set; } = "";

    public PetStatus Status { get; set; }

    public bool IsArchived { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public List<PetPhotoRef> Photos { get; set; } = [];
}

public sealed class PetPhotoRef
{
    public Guid Id { get; set; }

    public Guid PetId { get; set; }

    public Guid PhotoId { get; set; }

    public int SortOrder { get; set; }

    public bool IsCover { get; set; }
}

public sealed class ShelterProfile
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

    public List<ShelterNeed> Needs { get; set; } = [];
}

public sealed class ShelterNeed
{
    public Guid Id { get; set; }

    public Guid ShelterProfileId { get; set; }

    public string Title { get; set; } = "";

    public string Details { get; set; } = "";

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }
}

public static class ShelterSeed
{
    public static readonly Guid Id = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public static async Task EnsureAsync(CoreDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.ShelterProfiles.AnyAsync(cancellationToken))
        {
            return;
        }

        db.ShelterProfiles.Add(new ShelterProfile
        {
            Id = Id,
            Name = "Приют"
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class CoreDbContext(DbContextOptions<CoreDbContext> options) : DbContext(options)
{
    public DbSet<Pet> Pets => Set<Pet>();

    public DbSet<PetPhotoRef> PetPhotos => Set<PetPhotoRef>();

    public DbSet<ShelterProfile> ShelterProfiles => Set<ShelterProfile>();

    public DbSet<ShelterNeed> ShelterNeeds => Set<ShelterNeed>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("core");

        modelBuilder.Entity<Pet>(entity =>
        {
            entity.ToTable("pets");
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.AgeLabel).HasMaxLength(80);
            entity.Property(x => x.Character).HasMaxLength(2000);
            entity.Property(x => x.Health).HasMaxLength(2000);
            entity.Property(x => x.Story).HasMaxLength(8000);
            entity.Property(x => x.Species).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Sex).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Size).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Children).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.OtherAnimals).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(x => x.IsArchived);
            entity.HasMany(x => x.Photos)
                .WithOne()
                .HasForeignKey(x => x.PetId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PetPhotoRef>(entity =>
        {
            entity.ToTable("pet_photo_refs");
            entity.HasIndex(x => new { x.PetId, x.PhotoId }).IsUnique();
        });

        modelBuilder.Entity<ShelterProfile>(entity =>
        {
            entity.ToTable("shelter_profile");
            entity.Property(x => x.Name).HasMaxLength(120).IsRequired();
            entity.Property(x => x.About).HasMaxLength(8000);
            entity.Property(x => x.Phone).HasMaxLength(40);
            entity.Property(x => x.Email).HasMaxLength(200);
            entity.Property(x => x.Address).HasMaxLength(300);
            entity.Property(x => x.WhatsAppPhone).HasMaxLength(40);
            entity.Property(x => x.AdoptionRules).HasMaxLength(8000);
            entity.Property(x => x.HelpRequisites).HasMaxLength(4000);
            entity.HasMany(x => x.Needs)
                .WithOne()
                .HasForeignKey(x => x.ShelterProfileId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ShelterNeed>(entity =>
        {
            entity.ToTable("shelter_needs");
            entity.Property(x => x.Title).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Details).HasMaxLength(2000);
        });
    }
}
