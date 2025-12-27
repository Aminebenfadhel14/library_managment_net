using System;
using System.Threading.Tasks;
using System.Security.Claims;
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
        public LoansController(ILoanRepository loanRepo, IBookRepository bookRepo)
        {
            _loanRepo = loanRepo;
            _bookRepo = bookRepo;
        }

        public async Task<IActionResult> Index() => View(await _loanRepo.GetAllLoansAsync());

        public async Task<IActionResult> Create()
        {
            ViewBag.Books = new SelectList(await _bookRepo.GetAllBooksAsync(), "Id", "Title");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Loan loan)
        {
            if (ModelState.IsValid)
            {
                loan.LoanDate = DateTime.Now;
                // Set loan user to current user if not provided
                if (string.IsNullOrEmpty(loan.UserId))
                {
                    loan.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                }
                await _loanRepo.AddLoanAsync(loan);
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Books = new SelectList(await _bookRepo.GetAllBooksAsync(), "Id", "Title", loan.BookId);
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

