using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Court_Rental__Application.Models
{
    public class CourtBooking
    {
        [Key]
        public int BookingId { get; set; }

        [Required]
        public int CourtId { get; set; }

        [ForeignKey(nameof(CourtId))]
        public Court? Court { get; set; }

        [Required]
        public int RequestedByUserId { get; set; }

        [ForeignKey(nameof(RequestedByUserId))]
        public User? RequestedByUser { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime BookingDate { get; set; } = DateTime.Today.AddDays(1);

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan StartTime { get; set; }

        [Required]
        [DataType(DataType.Time)]
        public TimeSpan EndTime { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal TotalAmount { get; set; }

        // "Online Payment" or "Cash / On-site Payment"
        [Required]
        [StringLength(50)]
        public string SelectedPaymentMethod { get; set; } = "Cash / On-site Payment";

        // "Pending" or "Paid"
        [Required]
        [StringLength(30)]
        public string PaymentStatus { get; set; } = "Pending";

        // "Pending", "Approved", "Rejected", "Cancelled", "Completed"
        [Required]
        [StringLength(30)]
        public string BookingStatus { get; set; } = "Pending";

        [StringLength(300)]
        public string? Notes { get; set; }

        // Soft-delete flag for History section
        public bool IsArchived { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
