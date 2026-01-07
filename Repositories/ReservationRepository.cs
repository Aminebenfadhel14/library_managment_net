using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LibraryManagementSystem.Repositories
{
    public class ReservationRepository : IReservationRepository
    {
        private readonly LibraryContext _context;
        public ReservationRepository(LibraryContext context) { _context = context; }

        public async Task AddReservationAsync(Reservation reservation)
        {
            // Set expiration date (7 days from now)
            reservation.ExpirationDate = System.DateTime.Now.AddDays(7);
            
            // Calculate queue position
            var existingReservations = await _context.Reservations
                .Where(r => r.BookId == reservation.BookId && 
                           (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready))
                .OrderBy(r => r.ReservationDate)
                .ToListAsync();
            
            reservation.QueuePosition = existingReservations.Count + 1;
            
            _context.Reservations.Add(reservation);
            await _context.SaveChangesAsync();
            
            // Process queue to see if book is available
            await ProcessReservationQueueAsync(reservation.BookId);
        }

        public async Task DeleteReservationAsync(int id)
        {
            var reservation = await _context.Reservations.FindAsync(id);
            if (reservation != null)
            {
                var bookId = reservation.BookId;
                _context.Reservations.Remove(reservation);
                await _context.SaveChangesAsync();
                
                // Recalculate queue positions
                await ProcessReservationQueueAsync(bookId);
            }
        }

        public async Task<IEnumerable<Reservation>> GetAllReservationsAsync()
        {
            return await _context.Reservations
                .Include(r => r.Book)
                    .ThenInclude(b => b.Author)
                .Include(r => r.User)
                .OrderByDescending(r => r.ReservationDate)
                .ToListAsync();
        }

        public async Task<Reservation> GetActiveReservationByUserAndBookAsync(string userId, int bookId)
        {
            return await _context.Reservations
                .FirstOrDefaultAsync(r => r.UserId == userId && 
                                         r.BookId == bookId && 
                                         (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready));
        }

        public async Task<Reservation> GetReservationByIdAsync(int id)
        {
            return await _context.Reservations
                .Include(r => r.Book)
                    .ThenInclude(b => b.Author)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<IEnumerable<Reservation>> GetReservationsByBookIdAsync(int bookId)
        {
            return await _context.Reservations
                .Include(r => r.User)
                .Where(r => r.BookId == bookId)
                .OrderBy(r => r.QueuePosition)
                .ToListAsync();
        }

        public async Task<IEnumerable<Reservation>> GetReservationsByUserIdAsync(string userId)
        {
            return await _context.Reservations
                .Include(r => r.Book)
                    .ThenInclude(b => b.Author)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.ReservationDate)
                .ToListAsync();
        }

        public async Task<int> GetQueuePositionAsync(int bookId, int reservationId)
        {
            var reservation = await _context.Reservations.FindAsync(reservationId);
            if (reservation == null) return 0;
            
            var count = await _context.Reservations
                .CountAsync(r => r.BookId == bookId && 
                               r.Id != reservationId &&
                               r.ReservationDate < reservation.ReservationDate &&
                               (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready));
            
            return count + 1;
        }

        public async Task ProcessReservationQueueAsync(int bookId)
        {
            var book = await _context.Books.FindAsync(bookId);
            if (book == null) return;

            // If book is available, mark first pending reservation as ready
            if (book.IsAvailable)
            {
                var nextReservation = await _context.Reservations
                    .Where(r => r.BookId == bookId && r.Status == ReservationStatus.Pending)
                    .OrderBy(r => r.ReservationDate)
                    .FirstOrDefaultAsync();

                if (nextReservation != null)
                {
                    nextReservation.Status = ReservationStatus.Ready;
                    nextReservation.NotificationSentDate = System.DateTime.Now;
                    await _context.SaveChangesAsync();
                }
            }

            // Recalculate queue positions
            var reservations = await _context.Reservations
                .Where(r => r.BookId == bookId && 
                           (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready))
                .OrderBy(r => r.ReservationDate)
                .ToListAsync();

            int position = 1;
            foreach (var res in reservations)
            {
                res.QueuePosition = position++;
            }

            await _context.SaveChangesAsync();
        }

        public async Task UpdateReservationAsync(Reservation reservation)
        {
            _context.Reservations.Update(reservation);
            await _context.SaveChangesAsync();
            
            // Process queue after update
            await ProcessReservationQueueAsync(reservation.BookId);
        }
    }
}

