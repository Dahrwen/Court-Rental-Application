using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Court_Rental__Application.Models
{
    public class Court
    {
        [Key]
        public int CourtId { get; set; }

        [Required]
        public int OwnerId { get; set; }

        [ForeignKey(nameof(OwnerId))]
        public User? Owner { get; set; }

        [Required(ErrorMessage = "Court name is required.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Location or address is required.")]
        [StringLength(200)]
        public string Location { get; set; } = string.Empty;

        // "Indoor" or "Outdoor"
        [Required]
        [StringLength(30)]
        public string CourtType { get; set; } = "Indoor";

        [Required]
        [Range(0, 50000, ErrorMessage = "Hourly rate must be 0 or greater.")]
        [Column(TypeName = "decimal(10,2)")]
        public decimal HourlyRate { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan OpenTime { get; set; } = new TimeSpan(6, 0, 0); // 6:00 AM

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan CloseTime { get; set; } = new TimeSpan(22, 0, 0); // 10:00 PM

        // "Online Payment", "Cash / On-site Payment", or "Both"
        [Required]
        [StringLength(50)]
        public string AcceptedPaymentMethod { get; set; } = "Both";

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsAvailable { get; set; } = true;

        // Soft-delete flag so historical bookings remain intact
        public bool IsArchived { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public ICollection<OpenPlaySession> OpenPlaySessions { get; set; } = new List<OpenPlaySession>();
        public ICollection<CourtBooking> CourtBookings { get; set; } = new List<CourtBooking>();
    }
}
