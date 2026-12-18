using Microsoft.EntityFrameworkCore;
using TelegramAgent.Data.Entities;

namespace TelegramAgent.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.Property(p => p.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
            e.HasIndex(p => p.TelegramId).IsUnique();
            e.HasIndex(p => p.Email).IsUnique();

            e.Property(p => p.Email).HasMaxLength(120).IsRequired();
        });
    }
}