using Microsoft.EntityFrameworkCore;

namespace PlatformWellSync;

public class AppDbContext : DbContext
{
    public DbSet<Platform> Platforms => Set<Platform>();
    public DbSet<Well> Wells => Set<Well>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlServer(
            @"Server=(localdb)\MSSQLLocalDB;Database=PlatformWellDb;Trusted_Connection=True;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // IDs come from the API, so SQL Server must not auto-generate them
        mb.Entity<Platform>().Property(p => p.Id).ValueGeneratedNever();
        mb.Entity<Well>().Property(w => w.Id).ValueGeneratedNever();

        mb.Entity<Platform>()
            .HasMany(p => p.Wells)
            .WithOne(w => w.Platform)
            .HasForeignKey(w => w.PlatformId);
    }
}