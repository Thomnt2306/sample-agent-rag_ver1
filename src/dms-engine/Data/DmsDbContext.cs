using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DmsEngine.Data;

public class DmsDbContext : IdentityDbContext<ApplicationUser>
{
    public DbSet<Document> Documents { get; set; }
    public DbSet<DocumentType> DocumentTypes { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public DmsDbContext(DbContextOptions<DmsDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Document>()
            .Property(d => d.Status)
            .HasDefaultValue("pending");

        modelBuilder.Entity<Document>()
            .HasIndex(d => d.DocumentCode)
            .IsUnique()
            .HasFilter("document_code IS NOT NULL");

        modelBuilder.Entity<Document>()
            .HasIndex(d => d.DocType);

        modelBuilder.Entity<Document>()
            .HasIndex(d => d.IssuingOrg);

        modelBuilder.Entity<Document>()
            .HasIndex(d => d.IssuedDate);

        modelBuilder.Entity<Document>()
            .HasIndex(d => d.RetentionPeriod);

        modelBuilder.Entity<RefreshToken>()
            .HasIndex(rt => rt.Token)
            .IsUnique();

        modelBuilder.Entity<DocumentType>()
            .HasIndex(dt => dt.Code)
            .IsUnique();
    }
}
