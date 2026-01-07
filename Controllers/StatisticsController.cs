using System;
using System.Linq;
using System.Threading.Tasks;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class StatisticsController : Controller
    {
        private readonly ILoanRepository _loanRepo;
        private readonly IBookRepository _bookRepo;
        private readonly IReservationRepository _reservationRepo;

        public StatisticsController(
            ILoanRepository loanRepo,
            IBookRepository bookRepo,
            IReservationRepository reservationRepo)
        {
            _loanRepo = loanRepo;
            _bookRepo = bookRepo;
            _reservationRepo = reservationRepo;
        }

        public async Task<IActionResult> Index()
        {
            var allLoans = await _loanRepo.GetAllLoansAsync();
            var loansList = allLoans.ToList();

            // Statistics
            var totalLoans = loansList.Count;
            var activeLoans = loansList.Count(l => !l.ReturnDate.HasValue);
            var returnedLoans = loansList.Count(l => l.ReturnDate.HasValue);
            var totalAmount = loansList.Sum(l => l.Amount);
            var totalCollected = loansList.Where(l => l.ReturnDate.HasValue).Sum(l => l.Amount);
            var pendingAmount = loansList.Where(l => !l.ReturnDate.HasValue).Sum(l => l.Amount);

            ViewBag.TotalLoans = totalLoans;
            ViewBag.ActiveLoans = activeLoans;
            ViewBag.ReturnedLoans = returnedLoans;
            ViewBag.TotalAmount = totalAmount;
            ViewBag.TotalCollected = totalCollected;
            ViewBag.PendingAmount = pendingAmount;

            return View(loansList);
        }
    }
}

