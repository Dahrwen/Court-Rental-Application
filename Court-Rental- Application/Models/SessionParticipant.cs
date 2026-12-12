using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Court_Rental__Application.Models
{
    public class SessionParticipant
    {
        [Key]
        public int ParticipantId { get; set; }

        [Required]
        public int SessionId { get; set; }

        [ForeignKey(nameof(SessionId))]
        public OpenPlaySession? Session { get; set; }

        [Required]
        public int PlayerId { get; set; }

        [ForeignKey(nameof(PlayerId))]
        public User? Player { get; set; }

        // "Going" or "Withdrawn"
        [Required]
        [StringLength(30)]
        public string ParticipationStatus { get; set; } = "Going";

        // "Online Payment" or "Cash / On-site Payment"
        [Required]
        [StringLength(50)]
        public string SelectedPaymentMethod { get; set; } = "Cash / On-site Payment";

        // "Pending" or "Paid"
        [Required]
        [StringLength(30)]
        public string PaymentStatus { get; set; } = "Pending";

        public DateTime JoinedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }
    }
}
