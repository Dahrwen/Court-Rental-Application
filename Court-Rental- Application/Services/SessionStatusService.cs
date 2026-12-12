using Court_Rental__Application.Data;
using Microsoft.EntityFrameworkCore;

namespace Court_Rental__Application.Services
{
    public class SessionStatusService
    {
        private readonly ApplicationDbContext _context;

        public SessionStatusService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task SyncSessionStatusesAsync()
        {
            var now = DateTime.Now;

            var activeSessions = await _context.OpenPlaySessions
                .Where(s => !s.IsArchived && (s.Status == "Scheduled" || s.Status == "Rescheduled"))
                .ToListAsync();

            var updated = false;

            foreach (var session in activeSessions)
            {
                var sessionEndDateTime = session.SessionDate.Date.Add(session.EndTime);
                if (sessionEndDateTime <= now)
                {
                    session.Status = "Completed";
                    updated = true;
                }
            }

            if (updated)
            {
                await _context.SaveChangesAsync();
            }
        }
    }
}
