using System.Security.Claims;
using Court_Rental__Application.Data;
using Court_Rental__Application.Models;
using Court_Rental__Application.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Court_Rental__Application.Controllers
{
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public BookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Bookings (READ - Role-filtered active bookings)
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            var query = _context.CourtBookings
                .Include(b => b.Court)
                .Include(b => b.RequestedByUser)
                .Where(b => !b.IsArchived)
                .AsQueryable();

            if (User.IsInRole("CourtOwner"))
            {
                // Court Owners see incoming requests for courts they own
                query = query.Where(b => b.Court != null && b.Court.OwnerId == userId);
            }
            else if (!User.IsInRole("Admin"))
            {
                // Players & Organizers see their own submitted booking requests
                query = query.Where(b => b.RequestedByUserId == userId);
            }

            var bookings = await query
                .OrderByDescending(b => b.BookingDate)
                .ThenBy(b => b.StartTime)
                .ToListAsync();

            return View(bookings);
        }

        // GET: /Bookings/Create?courtId=1 (CREATE - Request a Court Booking)
        [HttpGet]
        public async Task<IActionResult> Create(int courtId)
        {
            var court = await _context.Courts.FirstOrDefaultAsync(c => c.CourtId == courtId && !c.IsArchived && c.IsAvailable);
            if (court == null)
            {
                TempData["ErrorMessage"] = "This court is currently unavailable for booking.";
                return RedirectToAction("Index", "Courts");
            }

            var defaultPayment = court.AcceptedPaymentMethod == "Online Payment"
                ? "Online Payment"
                : "Cash / On-site Payment";

            var model = new CourtBookingFormViewModel
            {
                CourtId = court.CourtId,
                CourtName = court.Name,
                Location = court.Location,
                HourlyRate = court.HourlyRate,
                OpenTime = court.OpenTime,
                CloseTime = court.CloseTime,
                CourtAcceptedPayment = court.AcceptedPaymentMethod,
                SelectedPaymentMethod = defaultPayment
            };

            return View(model);
        }

        // POST: /Bookings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CourtBookingFormViewModel model)
        {
            var court = await _context.Courts.FirstOrDefaultAsync(c => c.CourtId == model.CourtId && !c.IsArchived && c.IsAvailable);
            if (court == null)
            {
                return NotFound();
            }

            // Re-populate display fields in case of validation errors
            model.CourtName = court.Name;
            model.Location = court.Location;
            model.HourlyRate = court.HourlyRate;
            model.OpenTime = court.OpenTime;
            model.CloseTime = court.CloseTime;
            model.CourtAcceptedPayment = court.AcceptedPaymentMethod;

            if (model.BookingDate.Date < DateTime.Today)
            {
                ModelState.AddModelError("BookingDate", "Booking date cannot be in the past.");
            }

            if (model.EndTime <= model.StartTime)
            {
                ModelState.AddModelError("EndTime", "End time must be after start time.");
            }

            if (model.StartTime < court.OpenTime || model.EndTime > court.CloseTime)
            {
                ModelState.AddModelError("StartTime", $"Booking must be within operating hours ({court.OpenTime:hh\\:mm} - {court.CloseTime:hh\\:mm}).");
            }

            if (court.AcceptedPaymentMethod != "Both" && model.SelectedPaymentMethod != court.AcceptedPaymentMethod)
            {
                ModelState.AddModelError("SelectedPaymentMethod", $"This court only accepts {court.AcceptedPaymentMethod}.");
            }

            // Check for overlapping Pending or Approved bookings on the same court & date
            var hasConflict = await _context.CourtBookings.AnyAsync(b =>
                b.CourtId == court.CourtId &&
                !b.IsArchived &&
                b.BookingDate.Date == model.BookingDate.Date &&
                (b.BookingStatus == "Pending" || b.BookingStatus == "Approved") &&
                model.StartTime < b.EndTime &&
                model.EndTime > b.StartTime);

            if (hasConflict)
            {
                ModelState.AddModelError(string.Empty, "This time slot conflicts with an existing booking request. Please pick another time.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var durationHours = (decimal)(model.EndTime - model.StartTime).TotalHours;
            var totalAmount = Math.Round(durationHours * court.HourlyRate, 2);

            var booking = new CourtBooking
            {
                CourtId = court.CourtId,
                RequestedByUserId = GetCurrentUserId(),
                BookingDate = model.BookingDate.Date,
                StartTime = model.StartTime,
                EndTime = model.EndTime,
                TotalAmount = totalAmount,
                SelectedPaymentMethod = model.SelectedPaymentMethod,
                PaymentStatus = "Pending",
                BookingStatus = "Pending",
                Notes = model.Notes?.Trim(),
                CreatedAt = DateTime.Now
            };

            _context.CourtBookings.Add(booking);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Booking request submitted for {court.Name} (₱{totalAmount:N2}). Awaiting Court Owner approval.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Bookings/UpdateStatus (UPDATE - CourtOwner approves, rejects, or completes)
        [Authorize(Roles = "CourtOwner,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var booking = await _context.CourtBookings
                .Include(b => b.Court)
                .FirstOrDefaultAsync(b => b.BookingId == id && !b.IsArchived);

            if (booking == null || booking.Court == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && booking.Court.OwnerId != GetCurrentUserId())
            {
                return Forbid();
            }

            var allowedStatuses = new[] { "Approved", "Rejected", "Completed" };
            if (!allowedStatuses.Contains(status))
            {
                return BadRequest();
            }

            if (status == "Approved")
            {
                // Ensure no other Approved booking conflicts before confirming
                var overlap = await _context.CourtBookings.AnyAsync(b =>
                    b.BookingId != booking.BookingId &&
                    b.CourtId == booking.CourtId &&
                    !b.IsArchived &&
                    b.BookingDate.Date == booking.BookingDate.Date &&
                    b.BookingStatus == "Approved" &&
                    booking.StartTime < b.EndTime &&
                    booking.EndTime > b.StartTime);

                if (overlap)
                {
                    TempData["ErrorMessage"] = "Cannot approve: another booking is already approved for that exact time window.";
                    return RedirectToAction(nameof(Index));
                }
            }

            booking.BookingStatus = status;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Booking #{booking.BookingId} marked as {status}.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Bookings/TogglePayment (UPDATE - CourtOwner marks payment as Paid/Pending)
        [Authorize(Roles = "CourtOwner,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePayment(int id)
        {
            var booking = await _context.CourtBookings
                .Include(b => b.Court)
                .FirstOrDefaultAsync(b => b.BookingId == id && !b.IsArchived);

            if (booking == null || booking.Court == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && booking.Court.OwnerId != GetCurrentUserId())
            {
                return Forbid();
            }

            booking.PaymentStatus = booking.PaymentStatus == "Paid" ? "Pending" : "Paid";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Payment status for Booking #{booking.BookingId} set to {booking.PaymentStatus}.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Bookings/Cancel (UPDATE - Requester cancels own pending booking)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var booking = await _context.CourtBookings.FirstOrDefaultAsync(b => b.BookingId == id && !b.IsArchived);
            if (booking == null)
            {
                return NotFound();
            }

            if (booking.RequestedByUserId != GetCurrentUserId() && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            if (booking.BookingStatus != "Pending")
            {
                TempData["ErrorMessage"] = "Only Pending booking requests can be cancelled.";
                return RedirectToAction(nameof(Index));
            }

            booking.BookingStatus = "Cancelled";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Your booking request has been cancelled.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Bookings/Archive (SOFT-DELETE - Moves Completed/Rejected/Cancelled bookings to History)
        [Authorize(Roles = "CourtOwner,Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Archive(int id)
        {
            var booking = await _context.CourtBookings
                .Include(b => b.Court)
                .FirstOrDefaultAsync(b => b.BookingId == id && !b.IsArchived);

            if (booking == null || booking.Court == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && booking.Court.OwnerId != GetCurrentUserId())
            {
                return Forbid();
            }

            if (booking.BookingStatus == "Pending" || booking.BookingStatus == "Approved")
            {
                TempData["ErrorMessage"] = "Complete, reject, or cancel the booking before archiving it.";
                return RedirectToAction(nameof(Index));
            }

            booking.IsArchived = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Booking #{booking.BookingId} archived to History.";
            return RedirectToAction(nameof(Index));
        }

        private int GetCurrentUserId()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(idClaim, out var userId) ? userId : 0;
        }
    }
}
