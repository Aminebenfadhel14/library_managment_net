using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using System.Linq;

namespace LibraryManagementSystem.Repositories
{
    public class LoanRepository : ILoanRepository
    {
        private readonly LibraryContext _context;
        private readonly IReservationRepository _reservationRepo;
        public LoanRepository(LibraryContext context, IReservationRepository reservationRepo) 
        { 
            _context = context;
            _reservationRepo = reservationRepo;
        }

        public async Task AddLoanAsync(Loan loan)
        {
            // Set due date (14 days from loan date)
            if (loan.DueDate == default(DateTime))
            {
                loan.DueDate = loan.LoanDate.AddDays(14);
            }

            // Mark book unavailable when loan created
            var book = await _context.Books.FindAsync(loan.BookId);
            if (book != null)
            {
                book.IsAvailable = false;
            }

            // If loan comes from reservation, mark reservation as completed
            if (loan.ReservationId.HasValue)
            {
                var reservation = await _context.Reservations.FindAsync(loan.ReservationId.Value);
                if (reservation != null)
                {
                    reservation.Status = ReservationStatus.Completed;
                }
            }

            _context.Loans.Add(loan);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteLoanAsync(int id)
        {
            var loan = await _context.Loans.FindAsync(id);
            if (loan != null)
            {
                // If loan wasn't returned, mark book available
                if (!loan.ReturnDate.HasValue)
                {
                    var book = await _context.Books.FindAsync(loan.BookId);
                    if (book != null)
                    {
                        book.IsAvailable = true;
                    }
                }

                _context.Loans.Remove(loan);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<Loan>> GetAllLoansAsync()
        {
            return await _context.Loans.Include(l => l.Book).Include(l => l.User).ToListAsync();
        }

        public async Task<Loan> GetLoanByIdAsync(int id)
        {
            return await _context.Loans.Include(l => l.Book).Include(l => l.User).FirstOrDefaultAsync(l => l.Id == id);
        }

        public async Task UpdateLoanAsync(Loan loan)
        {
            // Detect return and mark book available
            var existing = await _context.Loans.AsNoTracking().FirstOrDefaultAsync(l => l.Id == loan.Id);

            // Evite le conflit de tracking si l'entité est déjà suivie dans le contexte
            var local = _context.Loans.Local.FirstOrDefault(l => l.Id == loan.Id);
            if (local != null)
            {
                _context.Entry(local).State = EntityState.Detached;
            }

            _context.Loans.Update(loan);

            // If ReturnDate now set (and wasn't before), mark book available and process reservations
            if (loan.ReturnDate.HasValue && (existing == null || !existing.ReturnDate.HasValue))
            {
                var book = await _context.Books.FindAsync(loan.BookId);
                if (book != null)
                {
                    book.IsAvailable = true;
                }
                
                // Process reservation queue for this book
                await _reservationRepo.ProcessReservationQueueAsync(loan.BookId);
            }

            await _context.SaveChangesAsync();
        }
    }
}

