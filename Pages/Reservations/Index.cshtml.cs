using Microsoft.AspNetCore.Mvc.RazorPages;
using LibraryManagementSystem.Repositories;
using System.Collections.Generic;
using System.Threading.Tasks;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.Linq;

namespace LibraryManagementSystem.Pages.Reservations
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly IReservationRepository _reservationRepo;
        private readonly ILoanRepository _loanRepo;

        public IndexModel(IReservationRepository reservationRepo, ILoanRepository loanRepo)
        {
            _reservationRepo = reservationRepo;
            _loanRepo = loanRepo;
        }

        public List<Reservation> Reservations { get; set; } = new();
        public List<Loan> ActiveLoans { get; set; } = new();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
            {
                Reservations = (await _reservationRepo.GetReservationsByUserIdAsync(userId))
                    .Where(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready)
                    .OrderBy(r => r.QueuePosition)
                    .ThenBy(r => r.ReservationDate)
                    .ToList();

                var allLoans = await _loanRepo.GetAllLoansAsync();
                ActiveLoans = allLoans
                    .Where(l => l.UserId == userId && !l.ReturnDate.HasValue)
                    .OrderBy(l => l.DueDate)
                    .ToList();
            }
        }

        public async Task<IActionResult> OnPostCancelAsync(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var reservation = await _reservationRepo.GetReservationByIdAsync(id);

            if (reservation == null)
            {
                return NotFound();
            }

            if (reservation.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            await _reservationRepo.DeleteReservationAsync(id);
            return RedirectToPage();
        }
    }
}

