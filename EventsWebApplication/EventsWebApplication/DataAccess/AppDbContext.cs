using EventsWebApplication.Models;
using Microsoft.EntityFrameworkCore;

namespace EventsWebApplication.DataAccess
{
    public sealed class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            :base(options)
        {   
        }

        public DbSet<Event> Events => Set<Event>();
        public DbSet<Booking> Bookings => Set<Booking>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

            
            modelBuilder.Entity<Event>(entity =>
            {
                entity.Property(p => p.Id).ValueGeneratedNever();
                entity.Property(p => p.StartAt).IsRequired();
                entity.Property(p => p.EndAt).IsRequired();
                entity.Property(p => p.TotalSeats).IsRequired();
            });

            modelBuilder.Entity<Booking>(entity =>
            {
                entity.Property(p => p.Id).ValueGeneratedNever();
                entity.Property(p => p.Status).HasConversion<string>();
                entity.HasOne(x => x.Event).WithMany(x => x.Bookings).HasForeignKey(x => x.EventId);
            });
        }
    }
}
