namespace Court_Rental__Application.Models.ViewModels
{
    public class HistoryViewModel
    {
        public string UserRole { get; set; } = string.Empty;
        public List<OpenPlaySession> ArchivedSessions { get; set; } = new();
        public List<CourtBooking> ArchivedBookings { get; set; } = new();
        public List<Court> ArchivedCourts { get; set; } = new();
    }
}
