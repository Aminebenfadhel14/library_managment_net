using LibraryManagementSystem.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LibraryManagementSystem.Repositories
{
    public interface IReservationRepository
    {
        Task<IEnumerable<Reservation>> GetAllReservationsAsync();
        Task<IEnumerable<Reservation>> GetReservationsByUserIdAsync(string userId);
        Task<IEnumerable<Reservation>> GetReservationsByBookIdAsync(int bookId);
        Task<Reservation> GetReservationByIdAsync(int id);
        Task<Reservation> GetActiveReservationByUserAndBookAsync(string userId, int bookId);
        Task AddReservationAsync(Reservation reservation);
        Task UpdateReservationAsync(Reservation reservation);
        Task DeleteReservationAsync(int id);
        Task<int> GetQueuePositionAsync(int bookId, int reservationId);
        Task ProcessReservationQueueAsync(int bookId);
    }
}

