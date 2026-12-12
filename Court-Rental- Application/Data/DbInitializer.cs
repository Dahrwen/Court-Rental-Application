using Court_Rental__Application.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Court_Rental__Application.Data
{
    public static class DbInitializer
    {
        public static void Initialize(IApplicationBuilder app)
        {
            using var scope = app.ApplicationServices.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Ensures all migrations are applied
            context.Database.Migrate();

            // Skip if users already exist
            if (context.Users.Any())
            {
                return;
            }

            var hasher = new PasswordHasher<User>();

            var admin = new User
            {
                FullName = "System Administrator",
                Email = "admin@picklehub.com",
                PhoneNumber = "0917-000-0001",
                Role = "Admin"
            };
            admin.PasswordHash = hasher.HashPassword(admin, "Admin123!");

            var owner = new User
            {
                FullName = "Marco Reyes (Court Owner)",
                Email = "owner@picklehub.com",
                PhoneNumber = "0917-000-0002",
                Role = "CourtOwner"
            };
            owner.PasswordHash = hasher.HashPassword(owner, "Owner123!");

            var organizer = new User
            {
                FullName = "Clara Santos (Organizer)",
                Email = "organizer@picklehub.com",
                PhoneNumber = "0917-000-0003",
                Role = "Organizer"
            };
            organizer.PasswordHash = hasher.HashPassword(organizer, "Org123!");

            var player = new User
            {
                FullName = "Alex Rivera (Player)",
                Email = "player@picklehub.com",
                PhoneNumber = "0917-000-0004",
                Role = "Player",
                SkillLevel = "Intermediate"
            };
            player.PasswordHash = hasher.HashPassword(player, "Player123!");

            context.Users.AddRange(admin, owner, organizer, player);
            context.SaveChanges();

            // Seed 2 starter pickleball courts
            var court1 = new Court
            {
                OwnerId = owner.UserId,
                Name = "SmashPoint Indoor Court A",
                Location = "128 Katipunan Ave, Quezon City",
                CourtType = "Indoor",
                HourlyRate = 450.00m,
                OpenTime = new TimeSpan(6, 0, 0),
                CloseTime = new TimeSpan(22, 0, 0),
                AcceptedPaymentMethod = "Both",
                Description = "Pro-grade acrylic cushion surface with tournament LED lighting and spectator benches.",
                IsAvailable = true
            };

            var court2 = new Court
            {
                OwnerId = owner.UserId,
                Name = "GreenCourt Open Air Arena",
                Location = "45 Commonwealth Sports Complex, QC",
                CourtType = "Outdoor",
                HourlyRate = 300.00m,
                OpenTime = new TimeSpan(6, 0, 0),
                CloseTime = new TimeSpan(21, 0, 0),
                AcceptedPaymentMethod = "Cash / On-site Payment",
                Description = "Covered outdoor pickleball court with windscreens and paddle rental counter.",
                IsAvailable = true
            };

            context.Courts.AddRange(court1, court2);
            context.SaveChanges();

            // Seed 1 starter Open Play session
            var starterSession = new OpenPlaySession
            {
                OrganizerId = organizer.UserId,
                CourtId = court1.CourtId,
                Title = "Weekend Dink & Drive Open Play",
                SessionDate = DateTime.Today.AddDays(2),
                StartTime = new TimeSpan(18, 0, 0),
                EndTime = new TimeSpan(21, 0, 0),
                MaxSlots = 16,
                SkillLevel = "All Levels",
                ParticipationFee = 200.00m,
                AcceptedPaymentMethod = "Both",
                Notes = "Bring your own paddle. Balls provided. Rotation paddle-stack system.",
                Status = "Scheduled"
            };

            context.OpenPlaySessions.Add(starterSession);
            context.SaveChanges();
        }
    }
}
