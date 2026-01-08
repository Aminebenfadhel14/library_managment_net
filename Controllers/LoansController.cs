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

        // Constructeur : on récupère les dépôts nécessaires
        public LoansController(ILoanRepository loanRepo, IBookRepository bookRepo, IReservationRepository reservationRepo)
        {
            _loanRepo = loanRepo;
            _bookRepo = bookRepo;
            _reservationRepo = reservationRepo;
        }

        // Liste des prêts (authentifié)
        public async Task<IActionResult> Index() => View(await _loanRepo.GetAllLoansAsync());

        // Formulaire de création d'un prêt (pré-rempli si bookId ou reservationId)
        public async Task<IActionResult> Create(int? bookId, int? reservationId)
        {
            var books = await _bookRepo.GetAllBooksAsync();
            ViewBag.Books = new SelectList(books, "Id", "Title", bookId);
            
            // Si bookId est fourni, on charge le livre pour l'affichage
            if (bookId.HasValue)
            {
                var selectedBook = await _bookRepo.GetBookByIdAsync(bookId.Value);
                ViewBag.SelectedBook = selectedBook;
            }
            
            // Si on vient d'une réservation, on garde l'info
            if (reservationId.HasValue)
            {
                ViewBag.ReservationId = reservationId.Value;
            }
            
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Loan loan, int? reservationId)
        {
            // Toujours lier le prêt à l'utilisateur connecté si rien n'est saisi
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(loan.UserId))
            {
                loan.UserId = currentUserId ?? string.Empty;
            }

            if (ModelState.IsValid)
            {
                // Date d'emprunt par défaut : maintenant
                if (loan.LoanDate == default(DateTime))
                {
                    loan.LoanDate = DateTime.Now;
                }

                // Date d'échéance par défaut : +14 jours
                if (loan.DueDate == default(DateTime))
                {
                    loan.DueDate = loan.LoanDate.AddDays(14);
                }

                // Montant par défaut si rien n'est saisi
                if (loan.Amount == 0)
                {
                    loan.Amount = 5.00m;
                }

                // Si on vient d'une réservation prête, on lie l'ID
                if (reservationId.HasValue)
                {
                    var reservation = await _reservationRepo.GetReservationByIdAsync(reservationId.Value);
                    if (reservation != null && reservation.UserId == loan.UserId && reservation.Status == ReservationStatus.Ready)
                    {
                        loan.ReservationId = reservationId.Value;
                    }
                }

                // Vérifier la dispo du livre avant de créer le prêt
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
            // Liste des livres pour éditer le prêt
            ViewBag.Books = new SelectList(await _bookRepo.GetAllBooksAsync(), "Id", "Title", loan.BookId);
            return View(loan);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(Loan loan)
        {
            // On préserve l'utilisateur et la réservation existants pour éviter un FK invalide
            var existing = await _loanRepo.GetLoanByIdAsync(loan.Id);
            if (existing == null) return NotFound();
            loan.UserId = existing.UserId;
            loan.ReservationId = loan.ReservationId ?? existing.ReservationId;

            if (ModelState.IsValid)
            {
                await _loanRepo.UpdateLoanAsync(loan);
                return RedirectToAction(nameof(Index));
            }
            // On réinjecte la liste des livres si validation échoue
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

            // Seul l'admin ou le propriétaire peut revenir ce prêt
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

            // On marque le retour maintenant et on sauvegarde
            loan.ReturnDate = DateTime.Now;
            await _loanRepo.UpdateLoanAsync(loan);

            return RedirectToAction(nameof(Index));
        }
    }
}

