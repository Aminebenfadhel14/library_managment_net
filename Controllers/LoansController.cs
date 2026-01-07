using System;
using System.Threading.Tasks;
using System.Security.Claims;
using System.Linq;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace LibraryManagementSystem.Controllers
{
    [Authorize] // All loan routes require authentication
    public class LoansController : Controller
    {
        private readonly ILoanRepository _loanRepo;
        private readonly IBookRepository _bookRepo;
        private readonly IReservationRepository _reservationRepo;
        public LoansController(ILoanRepository loanRepo, IBookRepository bookRepo, IReservationRepository reservationRepo)
        {
            _loanRepo = loanRepo;
            _bookRepo = bookRepo;
            _reservationRepo = reservationRepo;
        }

        public async Task<IActionResult> Index() => View(await _loanRepo.GetAllLoansAsync());

        public async Task<IActionResult> Create(int? bookId, int? reservationId)
        {
            var books = await _bookRepo.GetAllBooksAsync();
            ViewBag.Books = new SelectList(books, "Id", "Title", bookId);
            
            // If bookId is provided, get book details for display
            if (bookId.HasValue)
            {
                var selectedBook = await _bookRepo.GetBookByIdAsync(bookId.Value);
                ViewBag.SelectedBook = selectedBook;
            }
            
            // Check if coming from a reservation
            if (reservationId.HasValue)
            {
                ViewBag.ReservationId = reservationId.Value;
            }
            
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Loan loan, int? reservationId)
        {
            if (ModelState.IsValid)
            {
                // Set loan date if not provided
                if (loan.LoanDate == default(DateTime))
                {
                    loan.LoanDate = DateTime.Now;
                }

                // Set due date if not provided (14 days from loan date)
                if (loan.DueDate == default(DateTime))
                {
                    loan.DueDate = loan.LoanDate.AddDays(14);
                }

                // Set default amount if not provided
                if (loan.Amount == 0)
                {
                    loan.Amount = 5.00m;
                }

                // Set loan user to current user if not provided
                if (string.IsNullOrEmpty(loan.UserId))
                {
                    loan.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
                }

                // If coming from a reservation, link it
                if (reservationId.HasValue)
                {
                    var reservation = await _reservationRepo.GetReservationByIdAsync(reservationId.Value);
                    if (reservation != null && reservation.UserId == loan.UserId && reservation.Status == ReservationStatus.Ready)
                    {
                        loan.ReservationId = reservationId.Value;
                    }
                }

                // Validate book availability
                var book = await _bookRepo.GetBookByIdAsync(loan.BookId);
                if (book == null)
                {
                    ModelState.AddModelError("", "Book not found");
                }
                else if (!book.IsAvailable && !reservationId.HasValue)
                {
                    ModelState.AddModelError("", "This book is not available. Please make a reservation instead.");
                }
                else
                {
                    await _loanRepo.AddLoanAsync(loan);
                    return RedirectToAction(nameof(Index));
                }
            }
            ViewBag.Books = new SelectList(await _bookRepo.GetAllBooksAsync(), "Id", "Title", loan.BookId);
            if (loan.BookId > 0)
            {
                var selectedBook = await _bookRepo.GetBookByIdAsync(loan.BookId);
                ViewBag.SelectedBook = selectedBook;
            }
            return View(loan);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var loan = await _loanRepo.GetLoanByIdAsync(id);
            if (loan == null) return NotFound();
            ViewBag.Books = new SelectList(await _bookRepo.GetAllBooksAsync(), "Id", "Title", loan.BookId);
            return View(loan);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Loan loan)
        {
            if (ModelState.IsValid)
            {
                await _loanRepo.UpdateLoanAsync(loan);
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Books = new SelectList(await _bookRepo.GetAllBooksAsync(), "Id", "Title", loan.BookId);
            return View(loan);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var loan = await _loanRepo.GetLoanByIdAsync(id);
            if (loan == null) return NotFound();
            return View(loan);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _loanRepo.DeleteLoanAsync(id);
            return RedirectToAction(nameof(Index));
        }

        // Return flow - only loan owner or Admin can perform return
        public async Task<IActionResult> Return(int id)
        {
            var loan = await _loanRepo.GetLoanByIdAsync(id);
            if (loan == null) return NotFound();

            // Only admin or owner may view the return page
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && loan.UserId != userId)
            {
                return Forbid();
            }

            return View(loan);
        }

        [HttpPost, ActionName("Return")]
        public async Task<IActionResult> ReturnConfirmed(int id)
        {
            var loan = await _loanRepo.GetLoanByIdAsync(id);
            if (loan == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && loan.UserId != userId)
            {
                return Forbid();
            }

            loan.ReturnDate = DateTime.Now;
            await _loanRepo.UpdateLoanAsync(loan);

            return RedirectToAction(nameof(Index));
        }
    }
}

