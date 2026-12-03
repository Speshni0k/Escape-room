using Escape_room.Models;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Data
{
    // Also stores the keys that encrypt login cookies, so restarts and redeploys don't log everyone out.
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options), IDataProtectionKeyContext
    {
        public DbSet<Quest> Quests => Set<Quest>();
        public DbSet<Room> Rooms => Set<Room>();
        public DbSet<Zone> Zones => Set<Zone>();
        public DbSet<Item> Items => Set<Item>();
        public DbSet<ItemRecipe> Recipes => Set<ItemRecipe>();
        public DbSet<Run> Runs => Set<Run>();
        public DbSet<RunItem> RunItems => Set<RunItem>();
        public DbSet<RunZoneState> RunZoneStates => Set<RunZoneState>();
        public DbSet<PlayerProfile> Profiles => Set<PlayerProfile>();
        public DbSet<QuestReport> Reports => Set<QuestReport>();
        public DbSet<QuestRating> Ratings => Set<QuestRating>();
        public DbSet<StoredImage> Images => Set<StoredImage>();
        public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Quest>().HasIndex(q => new { q.IsPublished, q.IsHidden, q.CreatedAt });
            builder.Entity<Quest>().HasOne(q => q.Author).WithMany()
                .HasForeignKey(q => q.AuthorId).OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Room>().HasIndex(r => new { r.QuestId, r.Order }).IsUnique();
            builder.Entity<Room>().HasOne(r => r.MechanismGivesItem).WithMany()
                .HasForeignKey(r => r.MechanismGivesItemId).OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Zone>().Property(z => z.Type).HasConversion<string>().HasMaxLength(20);
            builder.Entity<Zone>().HasOne(z => z.GivesItem).WithMany()
                .HasForeignKey(z => z.GivesItemId).OnDelete(DeleteBehavior.SetNull);
            builder.Entity<Zone>().HasOne(z => z.RequiresItem).WithMany()
                .HasForeignKey(z => z.RequiresItemId).OnDelete(DeleteBehavior.SetNull);

            builder.Entity<ItemRecipe>().HasOne(r => r.ItemA).WithMany().HasForeignKey(r => r.ItemAId);
            builder.Entity<ItemRecipe>().HasOne(r => r.ItemB).WithMany().HasForeignKey(r => r.ItemBId);
            builder.Entity<ItemRecipe>().HasOne(r => r.ResultItem).WithMany().HasForeignKey(r => r.ResultItemId);

            builder.Entity<Run>().Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            builder.Entity<Run>().HasIndex(r => new { r.QuestId, r.Status });

            builder.Entity<RunItem>().HasKey(ri => new { ri.RunId, ri.ItemId });
            builder.Entity<RunZoneState>().HasKey(s => new { s.RunId, s.ZoneId });
            builder.Entity<RunRoomHint>().HasKey(h => new { h.RunId, h.RoomId });

            builder.Entity<PlayerProfile>().HasIndex(p => p.NormalizedName).IsUnique();
            builder.Entity<PlayerProfile>().HasOne(p => p.User).WithOne()
                .HasForeignKey<PlayerProfile>(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<QuestReport>().HasIndex(r => new { r.QuestId, r.ReporterId }).IsUnique();
            builder.Entity<QuestRating>().HasKey(r => new { r.QuestId, r.UserId });
            builder.Entity<QuestRating>().ToTable(t => t.HasCheckConstraint("CK_Ratings_Stars", "\"Stars\" BETWEEN 1 AND 5"));
        }
    }
}
