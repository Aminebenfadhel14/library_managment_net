using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace LibraryManagementSystem.Repositories
{
    public class LoanRepository : ILoanRepository
    {
        private readonly LibraryContext _context;
        public LoanRepository(LibraryContext context) { _context = context; }

        public async Task AddLoanAsync(Loan loan)
        {
            // Mark book unavailable when loan created
            var book = await _context.Books.FindAsync(loan.BookId);
            if (book != null)
            {
                book.IsAvailable = false;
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

            _context.Loans.Update(loan);

            // If ReturnDate now set (and wasn't before), mark book available
            if (loan.ReturnDate.HasValue && (existing == null || !existing.ReturnDate.HasValue))
            {
                var book = await _context.Books.FindAsync(loan.BookId);
                if (book != null)
                {
                    book.IsAvailable = true;
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}

