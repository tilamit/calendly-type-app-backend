using MeetingScheduler.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeetingScheduler.Persistence.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<AvailabilitySlot> AvailabilitySlots { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<CalendarSync> CalendarSyncs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            //User configuration
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Email).IsUnique();
                entity.HasIndex(e => e.GoogleId).IsUnique();
                
                entity.Property(e => e.Email).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.ProfilePicture).HasMaxLength(500);
            });

            //AvailabilitySlot configuration
            modelBuilder.Entity<AvailabilitySlot>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.HasOne(e => e.User)
                    .WithMany(u => u.AvailabilitySlots)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            //Booking configuration
            modelBuilder.Entity<Booking>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.HasIndex(e => e.BookingLink).IsUnique();
                entity.HasIndex(e => e.GoogleCalendarEventId);
                
                entity.Property(e => e.MeetingTitle).IsRequired().HasMaxLength(200);
                entity.Property(e => e.GuestName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.GuestEmail).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Status).HasMaxLength(50);
                
                entity.HasOne(e => e.User)
                    .WithMany(u => u.Bookings)
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                    
                entity.HasOne(e => e.AvailabilitySlot)
                    .WithMany()
                    .HasForeignKey(e => e.AvailabilitySlotId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            //CalendarSync configuration
            modelBuilder.Entity<CalendarSync>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.HasIndex(e => e.UserId).IsUnique();
                
                entity.HasOne(e => e.User)
                    .WithOne(u => u.CalendarSync)
                    .HasForeignKey<CalendarSync>(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}