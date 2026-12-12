using System.Security.Claims;
using Court_Rental__Application.Data;
using Court_Rental__Application.Models;
using Court_Rental__Application.Models.ViewModels;
using Court_Rental__Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Court_Rental__Application.Controllers
{
    public class OpenPlayController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly SessionStatusService _statusService;

        public OpenPlayController(ApplicationDbContext context, SessionStatusService statusService)
        {
            _context = context;
            _statusService = statusService;
        }

        // GET: /OpenPlay (READ - Browse Open Play sessions or view joined/hosted sessions)
        public async Task<IActionResult> Index(string? search, string? skillLevel, string? paymentMethod, bool mineOnly = false)
        {
            // Automatically mark past sessions as Completed before displaying
            await _statusService.SyncSessionStatusesAsync();

            var userId = GetCurrentUserId();

            var query = _context.OpenPlaySessions
                .Include(s => s.Organizer)
                .Include(s => s.Court)
                .Include(s => s.Participants)
                .Where(s => !s.IsArchived)
                .AsQueryable();

            if (mineOnly && userId > 0)
            {
                if (User.IsInRole("Organizer"))
                {
                    query = query.Where(s => s.OrganizerId == userId);
                }
                else if (User.IsInRole("Player"))
                {
                    query = query.Where(s => s.Participants.Any(p => p.PlayerId == userId && p.ParticipationStatus == "Going"));
                }
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(s =>
                    s.Title.ToLower().Contains(term) ||
                    (s.Court != null && (s.Court.Name.ToLower().Contains(term) || s.Court.Location.ToLower().Contains(term))) ||
                    (s.CustomVenueName != null && s.CustomVenueName.ToLower().Contains(term)));
            }

            if (!string.IsNullOrWhiteSpace(skillLevel) && skillLevel != "All")
            {
                query = query.Where(s => s.SkillLevel == skillLevel);
            }

            if (!string.IsNullOrWhiteSpace(paymentMethod) && paymentMethod != "All")
            {
                query = query.Where(s => s.AcceptedPaymentMethod == paymentMethod || s.AcceptedPaymentMethod == "Both");
            }

            ViewData["Search"] = search;
            ViewData["SkillLevel"] = skillLevel ?? "All";
            ViewData["PaymentMethod"] = paymentMethod ?? "All";
            ViewData["MineOnly"] = mineOnly;

            var sessions = await query
                .OrderBy(s => s.Status == "Completed" || s.Status == "Cancelled")
                .ThenBy(s => s.SessionDate)
                .ThenBy(s => s.StartTime)
                .ToListAsync();

            return View(sessions);
        }

        // GET: /OpenPlay/Details/5 (READ - Session info, join box for Players, participant roster for Organizers)
        public async Task<IActionResult> Details(int id)
        {
            await _statusService.SyncSessionStatusesAsync();

            var session = await _context.OpenPlaySessions
                .Include(s => s.Organizer)
                .Include(s => s.Court)
                .Include(s => s.Participants)
                    .ThenInclude(p => p.Player)
                .FirstOrDefaultAsync(s => s.SessionId == id);

            if (session == null)
            {
                return NotFound();
            }

            return View(session);
        }

        // GET: /OpenPlay/Create (CREATE - Organizer creates an Open Play session)
        [Authorize(Roles = "Organizer")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new OpenPlayFormViewModel
            {
                AvailableCourts = await GetCourtSelectListAsync()
            };
            return View(model);
        }

        // POST: /OpenPlay/Create
        [Authorize(Roles = "Organizer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(OpenPlayFormViewModel model)
        {
            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError("EndTime", "End time must be after start time.");
            }

            if (!model.CourtId.HasValue && string.IsNullOrWhiteSpace(model.CustomVenueName))
            {
                ModelState.AddModelError("CustomVenueName", "Please select a listed court or enter a custom venue location.");
            }

            if (!ModelState.IsValid)
            {
                model.AvailableCourts = await GetCourtSelectListAsync();
                return View(model);
            }

            var session = new OpenPlaySession
            {
                OrganizerId = GetCurrentUserId(),
                CourtId = model.CourtId,
                CustomVenueName = model.CourtId.HasValue ? null : model.CustomVenueName?.Trim(),
                Title = model.Title.Trim(),
                SessionDate = model.SessionDate.Date,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                MaxSlots = model.MaxSlots,
                SkillLevel = model.SkillLevel,
                ParticipationFee = model.ParticipationFee,
                AcceptedPaymentMethod = model.AcceptedPaymentMethod,
                Notes = model.Notes?.Trim(),
                Status = "Scheduled",
                IsArchived = false,
                CreatedAt = DateTime.Now
            };

            _context.OpenPlaySessions.Add(session);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Open Play session '{session.Title}' is now live!";
            return RedirectToAction(nameof(Details), new { id = session.SessionId });
        }

        // GET: /OpenPlay/Edit/5 (UPDATE - Organizer edits Open Play details)
        [Authorize(Roles = "Organizer,Admin")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var session = await _context.OpenPlaySessions.FirstOrDefaultAsync(s => s.SessionId == id && !s.IsArchived);
            if (session == null)
            {
                return NotFound();
            }

            if (!CanManageSession(session))
            {
                return Forbid();
            }

            var model = new OpenPlayFormViewModel
            {
                SessionId = session.SessionId,
                Title = session.Title,
                CourtId = session.CourtId,
                CustomVenueName = session.CustomVenueName,
                SessionDate = session.SessionDate,
                StartTime = session.StartTime,
                EndTime = session.EndTime,
                MaxSlots = session.MaxSlots,
                SkillLevel = session.SkillLevel,
                ParticipationFee = session.ParticipationFee,
                AcceptedPaymentMethod = session.AcceptedPaymentMethod,
                Notes = session.Notes,
                AvailableCourts = await GetCourtSelectListAsync()
            };

            return View(model);
        }

        // POST: /OpenPlay/Edit/5
        [Authorize(Roles = "Organizer,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, OpenPlayFormViewModel model)
        {
            if (id != model.SessionId)
            {
                return BadRequest();
            }

            var session = await _context.OpenPlaySessions
                .Include(s => s.Participants)
                .FirstOrDefaultAsync(s => s.SessionId == id && !s.IsArchived);

            if (session == null)
            {
                return NotFound();
            }

            if (!CanManageSession(session))
            {
                return Forbid();
            }

            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError("EndTime", "End time must be after start time.");
            }

            if (!model.CourtId.HasValue && string.IsNullOrWhiteSpace(model.CustomVenueName))
            {
                ModelState.AddModelError("CustomVenueName", "Please select a listed court or enter a custom venue location.");
            }

            if (model.MaxSlots < session.GoingCount)
            {
                ModelState.AddModelError("MaxSlots", $"Slots cannot be fewer than the {session.GoingCount} players already Going.");
            }

            if (!ModelState.IsValid)
            {
                model.AvailableCourts = await GetCourtSelectListAsync();
                return View(model);
            }

            session.Title = model.Title.Trim();
            session.CourtId = model.CourtId;
            session.CustomVenueName = model.CourtId.HasValue ? null : model.CustomVenueName?.Trim();
            session.SessionDate = model.SessionDate.Date;
            session.StartTime = model.StartTime;
            session.EndTime = model.EndTime;
            session.MaxSlots = model.MaxSlots;
            session.SkillLevel = model.SkillLevel;
            session.ParticipationFee = model.ParticipationFee;
            session.AcceptedPaymentMethod = model.AcceptedPaymentMethod;
            session.Notes = model.Notes?.Trim();

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Open Play session details updated.";
            return RedirectToAction(nameof(Details), new { id = session.SessionId });
        }

        // POST: /OpenPlay/UpdateStatus (UPDATE - Organizer changes status: Scheduled, Rescheduled, Cancelled, Completed)
        [Authorize(Roles = "Organizer,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var session = await _context.OpenPlaySessions.FirstOrDefaultAsync(s => s.SessionId == id && !s.IsArchived);
            if (session == null)
            {
                return NotFound();
            }

            if (!CanManageSession(session))
            {
                return Forbid();
            }

            var validStatuses = new[] { "Scheduled", "Rescheduled", "Cancelled", "Completed" };
            if (!validStatuses.Contains(status))
            {
                return BadRequest();
            }

            session.Status = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Session status changed to {status}.";
            return RedirectToAction(nameof(Details), new { id = session.SessionId });
        }

        // POST: /OpenPlay/Join (CREATE - Player joins an Open Play session)
        [Authorize(Roles = "Player")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(int sessionId, string selectedPaymentMethod)
        {
            await _statusService.SyncSessionStatusesAsync();

            var session = await _context.OpenPlaySessions
                .Include(s => s.Participants)
                .FirstOrDefaultAsync(s => s.SessionId == sessionId);

            if (session == null)
            {
                return NotFound();
            }

            // System rule: block joining Cancelled, Completed, or Archived sessions
            if (session.IsArchived || session.Status == "Cancelled" || session.Status == "Completed")
            {
                TempData["ErrorMessage"] = $"Cannot join: this session is {session.Status}.";
                return RedirectToAction(nameof(Details), new { id = sessionId });
            }

            if (session.AvailableSlots <= 0)
            {
                TempData["ErrorMessage"] = "This Open Play session is already full.";
                return RedirectToAction(nameof(Details), new { id = sessionId });
            }

            var validPayment = session.AcceptedPaymentMethod == "Both"
                ? (selectedPaymentMethod == "Online Payment" ? "Online Payment" : "Cash / On-site Payment")
                : session.AcceptedPaymentMethod;

            var playerId = GetCurrentUserId();
            var existingRecord = session.Participants.FirstOrDefault(p => p.PlayerId == playerId);

            if (existingRecord != null)
            {
                if (existingRecord.ParticipationStatus == "Going")
                {
                    TempData["ErrorMessage"] = "You have already joined this Open Play session.";
                    return RedirectToAction(nameof(Details), new { id = sessionId });
                }

                // Re-activate previously withdrawn registration
                existingRecord.ParticipationStatus = "Going";
                existingRecord.SelectedPaymentMethod = validPayment;
                existingRecord.UpdatedAt = DateTime.Now;
            }
            else
            {
                var participant = new SessionParticipant
                {
                    SessionId = sessionId,
                    PlayerId = playerId,
                    ParticipationStatus = "Going",
                    SelectedPaymentMethod = validPayment,
                    PaymentStatus = "Pending",
                    JoinedAt = DateTime.Now
                };
                _context.SessionParticipants.Add(participant);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "You're in! Your spot for this Open Play session is confirmed.";
            return RedirectToAction(nameof(Details), new { id = sessionId });
        }

        // POST: /OpenPlay/UpdateParticipation (UPDATE - Player toggles Going / Withdrawn)
        [Authorize(Roles = "Player")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateParticipation(int sessionId, string participationStatus)
        {
            await _statusService.SyncSessionStatusesAsync();

            var session = await _context.OpenPlaySessions
                .Include(s => s.Participants)
                .FirstOrDefaultAsync(s => s.SessionId == sessionId);

            if (session == null)
            {
                return NotFound();
            }

            if (session.IsArchived || session.Status == "Cancelled" || session.Status == "Completed")
            {
                TempData["ErrorMessage"] = $"Participation cannot be modified because the session is {session.Status}.";
                return RedirectToAction(nameof(Details), new { id = sessionId });
            }

            var playerId = GetCurrentUserId();
            var record = session.Participants.FirstOrDefault(p => p.PlayerId == playerId);
            if (record == null)
            {
                return NotFound();
            }

            if (participationStatus == "Going" && record.ParticipationStatus != "Going" && session.AvailableSlots <= 0)
            {
                TempData["ErrorMessage"] = "Cannot switch back to Going: all slots are currently filled.";
                return RedirectToAction(nameof(Details), new { id = sessionId });
            }

            record.ParticipationStatus = participationStatus == "Going" ? "Going" : "Withdrawn";
            record.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = record.ParticipationStatus == "Going"
                ? "Participation status updated to Going."
                : "You have withdrawn from this session and freed up your slot.";

            return RedirectToAction(nameof(Details), new { id = sessionId });
        }

        // POST: /OpenPlay/ToggleParticipantPayment (UPDATE - Organizer marks player payment Paid/Pending)
        [Authorize(Roles = "Organizer,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleParticipantPayment(int participantId)
        {
            var participant = await _context.SessionParticipants
                .Include(p => p.Session)
                .FirstOrDefaultAsync(p => p.ParticipantId == participantId);

            if (participant == null || participant.Session == null)
            {
                return NotFound();
            }

            if (!CanManageSession(participant.Session))
            {
                return Forbid();
            }

            participant.PaymentStatus = participant.PaymentStatus == "Paid" ? "Pending" : "Paid";
            participant.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Player payment marked as {participant.PaymentStatus}.";
            return RedirectToAction(nameof(Details), new { id = participant.SessionId });
        }

        // POST: /OpenPlay/Archive (DELETE / SOFT-ARCHIVE - Moves Completed or Cancelled session to History)
        [Authorize(Roles = "Organizer,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Archive(int id)
        {
            await _statusService.SyncSessionStatusesAsync();

            var session = await _context.OpenPlaySessions.FirstOrDefaultAsync(s => s.SessionId == id && !s.IsArchived);
            if (session == null)
            {
                return NotFound();
            }

            if (!CanManageSession(session))
            {
                return Forbid();
            }

            if (session.Status != "Completed" && session.Status != "Cancelled")
            {
                TempData["ErrorMessage"] = "Only Completed or Cancelled sessions can be archived. Change the session status first.";
                return RedirectToAction(nameof(Details), new { id = session.SessionId });
            }

            session.IsArchived = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Session '{session.Title}' has been archived to History.";
            return RedirectToAction(nameof(History));
        }

        // GET: /OpenPlay/History (READ - Role-filtered History & Archives)
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> History()
        {
            await _statusService.SyncSessionStatusesAsync();

            var userId = GetCurrentUserId();
            var role = User.FindFirstValue(ClaimTypes.Role) ?? "Player";

            var model = new HistoryViewModel { UserRole = role };

            // 1. Archived Open Play Sessions (or Completed/Cancelled historical sessions)
            var sessionQuery = _context.OpenPlaySessions
                .Include(s => s.Organizer)
                .Include(s => s.Court)
                .Include(s => s.Participants)
                .Where(s => s.IsArchived || s.Status == "Completed" || s.Status == "Cancelled")
                .AsQueryable();

            if (role == "Player")
            {
                sessionQuery = sessionQuery.Where(s => s.Participants.Any(p => p.PlayerId == userId));
            }
            else if (role == "Organizer")
            {
                sessionQuery = sessionQuery.Where(s => s.OrganizerId == userId);
            }
            else if (role == "CourtOwner")
            {
                sessionQuery = sessionQuery.Where(s => s.Court != null && s.Court.OwnerId == userId);
            }

            model.ArchivedSessions = await sessionQuery
                .OrderByDescending(s => s.SessionDate)
                .ToListAsync();

            // 2. Archived / Completed Court Bookings
            var bookingQuery = _context.CourtBookings
                .Include(b => b.Court)
                .Include(b => b.RequestedByUser)
                .Where(b => b.IsArchived || b.BookingStatus == "Completed" || b.BookingStatus == "Rejected" || b.BookingStatus == "Cancelled")
                .AsQueryable();

            if (role == "CourtOwner")
            {
                bookingQuery = bookingQuery.Where(b => b.Court != null && b.Court.OwnerId == userId);
            }
            else if (role != "Admin")
            {
                bookingQuery = bookingQuery.Where(b => b.RequestedByUserId == userId);
            }

            model.ArchivedBookings = await bookingQuery
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();

            // 3. Archived Courts (for CourtOwner & Admin)
            if (role == "CourtOwner" || role == "Admin")
            {
                var courtQuery = _context.Courts
                    .Include(c => c.Owner)
                    .Where(c => c.IsArchived)
                    .AsQueryable();

                if (role == "CourtOwner")
                {
                    courtQuery = courtQuery.Where(c => c.OwnerId == userId);
                }

                model.ArchivedCourts = await courtQuery
                    .OrderByDescending(c => c.CreatedAt)
                    .ToListAsync();
            }

            return View(model);
        }

        private async Task<List<SelectListItem>> GetCourtSelectListAsync()
        {
            var courts = await _context.Courts
                .Where(c => !c.IsArchived && c.IsAvailable)
                .OrderBy(c => c.Name)
                .ToListAsync();

            return courts.Select(c => new SelectListItem
            {
                Value = c.CourtId.ToString(),
                Text = $"{c.Name} — {c.Location}"
            }).ToList();
        }

        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var userId) ? userId : 0;
        }

        private bool CanManageSession(OpenPlaySession session)
        {
            if (User.IsInRole("Admin")) return true;
            return User.IsInRole("Organizer") && session.OrganizerId == GetCurrentUserId();
        }
    }
}
