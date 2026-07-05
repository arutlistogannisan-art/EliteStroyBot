using EliteStroy.Bot.Models;
using Microsoft.EntityFrameworkCore;

namespace EliteStroy.Bot.Data;

public class EliteStroyDbContext : DbContext
{
    public EliteStroyDbContext(DbContextOptions<EliteStroyDbContext> options) : base(options)
    {
    }

    public DbSet<UserProfile> Users => Set<UserProfile>();
    public DbSet<ConstructionObject> ConstructionObjects => Set<ConstructionObject>();
    public DbSet<DailyReport> DailyReports => Set<DailyReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserProfile>()
            .HasIndex(x => x.TelegramUserId)
            .IsUnique();

        modelBuilder.Entity<ConstructionObject>()
            .HasIndex(x => x.ClientTelegramUserId);

        modelBuilder.Entity<DailyReport>()
            .HasIndex(x => new { x.ConstructionObjectId, x.WorkDate });
    }
}
