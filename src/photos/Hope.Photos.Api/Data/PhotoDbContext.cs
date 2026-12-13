using Microsoft.EntityFrameworkCore;

namespace Hope.Photos.Api.Data;

public sealed class PhotoFile
{
    public Guid Id { get; set; }

    public string ObjectKey { get; set; } = "";

    public string ThumbKey { get; set; } = "";

    public string ContentType { get; set; } = "image/jpeg";

    public long SizeBytes { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class PhotoDbContext(DbContextOptions<PhotoDbContext> options) : DbContext(options)
{
    public DbSet<PhotoFile> Photos => Set<PhotoFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("photos");
        modelBuilder.Entity<PhotoFile>(entity =>
        {
            entity.ToTable("photo_files");
            entity.Property(x => x.ObjectKey).HasMaxLength(300).IsRequired();
            entity.Property(x => x.ThumbKey).HasMaxLength(300).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(80).IsRequired();
        });
    }
}
