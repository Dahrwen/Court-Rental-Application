using System.ComponentModel.DataAnnotations;

namespace Court_Rental__Application.Models.ViewModels
{
    public class CourtBookingFormViewModel
    {
        public int CourtId { get; set; }

        // Display-only court details
        public string CourtName { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public decimal HourlyRate { get; set; }
        public TimeSpan OpenTime { get; set; }
        public TimeSpan CloseTime { get; set; }
        public string CourtAcceptedPayment { get; set; } = "Both";

        [Required(ErrorMessage = "Booking date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Booking Date")]
        public DateTime BookingDate { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Start time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Start Time")]
        public TimeSpan StartTime { get; set; } = new TimeSpan(16, 0, 0);

        [Required(ErrorMessage = "End time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "End Time")]
        public TimeSpan EndTime { get; set; } = new TimeSpan(18, 0, 0);

        [Required(ErrorMessage = "Please select a payment method.")]
        [Display(Name = "Payment Method")]
        public string SelectedPaymentMethod { get; set; } = "Cash / On-site Payment";

        [StringLength(300)]
        [Display(Name = "Notes for Court Owner (Optional)")]
        public string? Notes { get; set; }
    }
}
