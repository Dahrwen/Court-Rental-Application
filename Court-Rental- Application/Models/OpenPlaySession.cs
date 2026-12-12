using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Court_Rental__Application.Models
{
    public class OpenPlaySession
    {
        [Key]
        public int SessionId { get; set; }

        [Required]
        public int OrganizerId { get; set; }

        [ForeignKey(nameof(OrganizerId))]
        public User? Organizer { get; set; }

        // Optional link to a registered platform court
        public int? CourtId { get; set; }

        [ForeignKey(nameof(CourtId))]
        public Court? Court { get; set; }

        // Used if Organizer specifies an external venue instead of a listed CourtId
        [StringLength(150)]
        public string? CustomVenueName { get; set; }

        [Required(ErrorMessage = "Session title is required.")]
        [StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateTime SessionDate { get; set; } = DateTime.Today.AddDays(1);

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan StartTime { get; set; } = new TimeSpan(18, 0, 0);

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan EndTime { get; set; } = new TimeSpan(21, 0, 0);

        [Required]
        [Range(2, 100, ErrorMessage = "Slots must be between 2 and 100.")]
        public int MaxSlots { get; set; } = 12;

        // "Beginner", "Intermediate", "Advanced", "All Levels"
        [Required]
        [StringLength(30)]
        public string SkillLevel { get; set; } = "All Levels";

        [Required]
        [Range(0, 10000)]
        [Column(TypeName = "decimal(10,2)")]
        public decimal ParticipationFee { get; set; }

        // "Online Payment", "Cash / On-site Payment", or "Both"
        [Required]
        [StringLength(50)]
        public string AcceptedPaymentMethod { get; set; } = "Cash / On-site Payment";

        [StringLength(500)]
        public string? Notes { get; set; }

        // "Scheduled", "Rescheduled", "Cancelled", "Completed"
        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Scheduled";

        // Soft-delete flag for History section
        public bool IsArchived { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Property
        public ICollection<SessionParticipant> Participants { get; set; } = new List<SessionParticipant>();

        // Computed helpers (not stored as SQL columns)
        [NotMapped]
        public int GoingCount => Participants?.Count(p => p.ParticipationStatus == "Going") ?? 0;

        [NotMapped]
        public int AvailableSlots => Math.Max(0, MaxSlots - GoingCount);

        [NotMapped]
        public string VenueDisplay => Court != null
            ? $"{Court.Name} ({Court.Location})"
            : (!string.IsNullOrWhiteSpace(CustomVenueName) ? CustomVenueName : "Venue TBA");
    }
}
