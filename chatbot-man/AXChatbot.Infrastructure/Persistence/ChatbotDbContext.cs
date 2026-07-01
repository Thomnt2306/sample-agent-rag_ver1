using AXChatbot.Domain.Entities;
using AXChatbot.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AXChatbot.Infrastructure.Persistence;

public class ChatbotDbContext(DbContextOptions<ChatbotDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<LLMConfig> LLMConfigs => Set<LLMConfig>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // AppUser
        builder.Entity<AppUser>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.Username).HasMaxLength(100).HasDefaultValue(string.Empty);
            e.HasIndex(x => x.Username).IsUnique().HasFilter("\"Username\" <> ''");
            e.Property(x => x.FullName).HasMaxLength(256);
            e.Property(x => x.Email).IsRequired(false).HasMaxLength(256);
            e.HasIndex(x => x.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL AND \"Email\" <> ''");
            e.Property(x => x.PasswordHash).IsRequired();
            e.Property(x => x.Role).HasConversion<string>();
            e.HasMany(x => x.Sessions).WithOne(s => s.User).HasForeignKey(s => s.UserId);
            e.HasMany(x => x.RefreshTokens).WithOne(t => t.User).HasForeignKey(t => t.UserId);
        });

        // LLMConfig
        builder.Entity<LLMConfig>(e =>
        {
            e.ToTable("llm_configs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).IsRequired().HasMaxLength(128);
            e.Property(x => x.BaseUrl).IsRequired().HasMaxLength(512);
            e.Property(x => x.Model).IsRequired().HasMaxLength(128);
            e.Property(x => x.ApiKeyEncrypted).IsRequired();
        });

        // Session
        builder.Entity<Session>(e =>
        {
            e.ToTable("sessions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).IsRequired().HasMaxLength(200);
            e.Property(x => x.Status).HasConversion<string>();
            e.HasOne(x => x.LLMConfig).WithMany().HasForeignKey(x => x.LLMConfigId).OnDelete(DeleteBehavior.SetNull);
            e.HasMany(x => x.Messages).WithOne(m => m.Session).HasForeignKey(m => m.SessionId);
        });

        // Message
        builder.Entity<Message>(e =>
        {
            e.ToTable("messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Role).HasConversion<string>();
            e.Property(x => x.Content).IsRequired();
        });

        // RefreshToken
        builder.Entity<RefreshToken>(e =>
        {
            e.ToTable("refresh_tokens");
            e.HasKey(x => x.Id);
            e.Property(x => x.Token).IsRequired().HasMaxLength(512);
            e.HasIndex(x => x.Token).IsUnique();
        });

        // AuditLog
        builder.Entity<AuditLog>(e =>
        {
            e.ToTable("audit_logs");
            e.HasKey(x => x.Id);
            e.Property(x => x.Action).IsRequired().HasMaxLength(128);
        });
    }
}
