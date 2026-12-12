using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Court_Rental__Application.Models.ViewModels
{
    public class OpenPlayFormViewModel
    {
        public int SessionId { get; set; }

        [Required(ErrorMessage = "Session title is required.")]
        [StringLength(120)]
        [Display(Name = "Session Title")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Select Listed Court (Optional)")]
        public int? CourtId { get; set; }

        [StringLength(150)]
        [Display(Name = "Or Enter Custom Venue / Location")]
        public string? CustomVenueName { get; set; }

        [Required(ErrorMessage = "Session date is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Session Date")]
        public DateTime SessionDate { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Start time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "Start Time")]
        public TimeSpan StartTime { get; set; } = new TimeSpan(18, 0, 0);

        [Required(ErrorMessage = "End time is required.")]
        [DataType(DataType.Time)]
        [Display(Name = "End Time")]
        public TimeSpan EndTime { get; set; } = new TimeSpan(21, 0, 0);

        [Required]
        [Range(2, 100, ErrorMessage = "Available slots must be between 2 and 100.")]
        [Display(Name = "Available Player Slots")]
        public int MaxSlots { get; set; } = 12;

        [Required]
        [Display(Name = "Playing Level")]
        public string SkillLevel { get; set; } = "All Levels";

        [Required]
        [Range(0, 10000, ErrorMessage = "Fee must be 0 or greater.")]
        [Display(Name = "Participation Fee (₱)")]
        public decimal ParticipationFee { get; set; } = 150.00m;

        [Required]
        [Display(Name = "Accepted Payment Method")]
        public string AcceptedPaymentMethod { get; set; } = "Cash / On-site Payment";

        [StringLength(500)]
        [Display(Name = "Additional Session Notes")]
        public string? Notes { get; set; }

        // Dropdown options for registered platform courts
        public List<SelectListItem> AvailableCourts { get; set; } = new();
    }
}
