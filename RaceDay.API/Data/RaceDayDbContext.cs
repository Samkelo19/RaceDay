
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Models;

namespace RaceDay.API.Data
{
    public class RaceDayDbContext : DbContext
    {
        public RaceDayDbContext(
            DbContextOptions<RaceDayDbContext> options)
            : base(options)
        {
        }

        public DbSet<AppUser> Users => Set<AppUser>();

        public DbSet<RaceEvent> Events => Set<RaceEvent>();

        public DbSet<RaceCategory> Categories
            => Set<RaceCategory>();

        public DbSet<Enrolment> Enrolments
            => Set<Enrolment>();

        public DbSet<RaceResult> Results
            => Set<RaceResult>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AppUser>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<RaceEvent>()
                .Property(e => e.DistanceKm)
                .HasPrecision(8, 2);

            modelBuilder.Entity<Enrolment>()
                .HasIndex(e => new {
                    e.ParticipantId,
                    e.RaceEventId
                })
                .IsUnique();

            modelBuilder.Entity<Enrolment>()
                .HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(e => e.ParticipantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RaceEvent>()
                .HasOne<AppUser>()
                .WithMany()
                .HasForeignKey(e => e.OrganiserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RaceCategory>()
                .HasOne<RaceEvent>()
                .WithMany()
                .HasForeignKey(c => c.RaceEventId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Enrolment>()
                .HasOne<RaceEvent>()
                .WithMany()
                .HasForeignKey(e => e.RaceEventId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Enrolment>()
                .HasOne<RaceCategory>()
                .WithMany()
                .HasForeignKey(e => e.RaceCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RaceResult>()
                .HasOne<Enrolment>()
                .WithMany()
                .HasForeignKey(r => r.EnrolmentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RaceResult>()
                .HasIndex(r => r.EnrolmentId)
                .IsUnique();
        }
    }
}
