namespace Court_Rental__Application.Models.ViewModels
{
    public class DashboardViewModel
    {
        public bool IsAuthenticated { get; set; }
        public string UserRole { get; set; } = "Guest";
        public string UserName { get; set; } = string.Empty;
        public string? SkillLevel { get; set; }

        // Public / Discovery Data
        public List<OpenPlaySession> UpcomingOpenPlay { get; set; } = new();
        public List<Court> FeaturedCourts { get; set; } = new();

        // Player Dashboard Data
        public List<SessionParticipant> MyJoinedSessions { get; set; } = new();
        public List<CourtBooking> MyBookings { get; set; } = new();

        // Organizer Dashboard Data
        public List<OpenPlaySession> MyHostedSessions { get; set; } = new();
        public int TotalHostedPlayers { get; set; }

        // Court Owner Dashboard Data
        public List<Court> MyOwnedCourts { get; set; } = new();
        public List<CourtBooking> IncomingBookingRequests { get; set; } = new();
        public decimal ConfirmedRevenue { get; set; }

        // Admin Dashboard Data
        public int TotalUsersCount { get; set; }
        public int TotalActiveCourtsCount { get; set; }
        public int TotalActiveSessionsCount { get; set; }
        public int TotalPendingBookingsCount { get; set; }
        public List<Court> AllPlatformCourts { get; set; } = new();
        public List<User> RecentUsers { get; set; } = new();
    }
}
