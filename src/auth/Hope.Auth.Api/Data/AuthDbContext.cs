using Microsoft.EntityFrameworkCore;

namespace Hope.Auth.Api.Data;

public sealed class AdminAccount
{
    public Guid Id { get; set; }

    public string Login { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options)
{
    public DbSet<AdminAccount> Admins => Set<AdminAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("auth");
        modelBuilder.Entity<AdminAccount>(entity =>
        {
            entity.ToTable("admins");
            entity.Property(x => x.Login).HasMaxLength(80).IsRequired();
            entity.HasIndex(x => x.Login).IsUnique();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        });
    }
}
