using Court_Rental__Application.Models;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace Court_Rental__Application.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Court> Courts => Set<Court>();
        public DbSet<OpenPlaySession> OpenPlaySessions => Set<OpenPlaySession>();
        public DbSet<SessionParticipant> SessionParticipants => Set<SessionParticipant>();
        public DbSet<CourtBooking> CourtBookings => Set<CourtBooking>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. Unique Email constraint per user
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // 2. Prevent duplicate registrations for the same player in the same session
            modelBuilder.Entity<SessionParticipant>()
                .HasIndex(sp => new { sp.SessionId, sp.PlayerId })
                .IsUnique();

            // 3. Configure relationships with DeleteBehavior.Restrict to avoid SQL Server cascade cycles
            modelBuilder.Entity<Court>()
                .HasOne(c => c.Owner)
                .WithMany(u => u.OwnedCourts)
                .HasForeignKey(c => c.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OpenPlaySession>()
                .HasOne(s => s.Organizer)
                .WithMany(u => u.OrganizedSessions)
                .HasForeignKey(s => s.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OpenPlaySession>()
                .HasOne(s => s.Court)
                .WithMany(c => c.OpenPlaySessions)
                .HasForeignKey(s => s.CourtId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<SessionParticipant>()
                .HasOne(sp => sp.Session)
                .WithMany(s => s.Participants)
                .HasForeignKey(sp => sp.SessionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SessionParticipant>()
                .HasOne(sp => sp.Player)
                .WithMany(u => u.SessionParticipations)
                .HasForeignKey(sp => sp.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CourtBooking>()
                .HasOne(cb => cb.Court)
                .WithMany(c => c.CourtBookings)
                .HasForeignKey(cb => cb.CourtId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CourtBooking>()
                .HasOne(cb => cb.RequestedByUser)
                .WithMany(u => u.CourtBookings)
                .HasForeignKey(cb => cb.RequestedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
