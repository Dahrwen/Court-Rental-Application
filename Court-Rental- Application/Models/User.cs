using System.ComponentModel.DataAnnotations;

namespace Court_Rental__Application.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Phone]
        [StringLength(25)]
        public string? PhoneNumber { get; set; }

        // Roles: "Player", "Organizer", "CourtOwner", "Admin"
        [Required]
        [StringLength(30)]
        public string Role { get; set; } = "Player";

        // Player-specific profile attribute: "Beginner", "Intermediate", "Advanced"
        [StringLength(30)]
        public string? SkillLevel { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public ICollection<Court> OwnedCourts { get; set; } = new List<Court>();
        public ICollection<OpenPlaySession> OrganizedSessions { get; set; } = new List<OpenPlaySession>();
        public ICollection<SessionParticipant> SessionParticipations { get; set; } = new List<SessionParticipant>();
        public ICollection<CourtBooking> CourtBookings { get; set; } = new List<CourtBooking>();
    }
}
