using Microsoft.EntityFrameworkCore;
using TermalKamera.Domain.Entities;

namespace TermalKamera.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ThermalRecord> ThermalRecords => Set<ThermalRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ThermalRecord>(e =>
        {
            e.HasKey(r => r.Id);

            // Severity is a computed C# property — we store it as a shadow column
            // by simply ignoring it and letting the computed property work at runtime.
            e.Ignore(r => r.Severity);

            e.HasIndex(r => new { r.SourcePdfPathHash, r.PageIndex }).IsUnique();
            e.HasIndex(r => new { r.Machine, r.Equipment, r.Zone, r.CapturedAt });
        });
    }
}
