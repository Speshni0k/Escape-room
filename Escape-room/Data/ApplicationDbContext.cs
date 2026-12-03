using Escape_room.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Escape_room.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        public DbSet<Quest> Quests => Set<Quest>();
        public DbSet<Room> Rooms => Set<Room>();
        public DbSet<Zone> Zones => Set<Zone>();
        public DbSet<Item> Items => Set<Item>();
        public DbSet<Run> Runs => Set<Run>();
        public DbSet<RunItem> RunItems => Set<RunItem>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Room>().HasIndex(r => new { r.QuestId, r.Order }).IsUnique();

            builder.Entity<Zone>().Property(z => z.Type).HasConversion<string>().HasMaxLength(20);
            builder.Entity<Zone>().HasOne(z => z.GivesItem).WithMany()
                .HasForeignKey(z => z.GivesItemId).OnDelete(DeleteBehavior.SetNull);
            builder.Entity<Zone>().HasOne(z => z.RequiresItem).WithMany()
                .HasForeignKey(z => z.RequiresItemId).OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Run>().Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            builder.Entity<Run>().HasIndex(r => new { r.QuestId, r.Status });

            builder.Entity<RunItem>().HasKey(ri => new { ri.RunId, ri.ItemId });
        }
    }
}
