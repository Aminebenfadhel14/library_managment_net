using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace LibraryManagementSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [IgnoreAntiforgeryToken] // API endpoints don't need anti-forgery tokens
    public class ReservationsApiController : ControllerBase
    {
        private readonly IReservationRepository _reservationRepo;
        private readonly IBookRepository _bookRepo;
        private readonly ILoanRepository _loanRepo;

        public ReservationsApiController(
            IReservationRepository reservationRepo,
            IBookRepository bookRepo,
            ILoanRepository loanRepo)
        {
            _reservationRepo = reservationRepo;
            _bookRepo = bookRepo;
            _loanRepo = loanRepo;
        }

        [HttpPost("reserve/{bookId}")]
        public async Task<IActionResult> ReserveBook(int bookId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { success = false, message = "User not authenticated" });
            }

            // Check if book exists
            var book = await _bookRepo.GetBookByIdAsync(bookId);
            if (book == null)
            {
                return NotFound(new { success = false, message = "Book not found" });
            }

            // Check if user already has an active reservation for this book
            var existingReservation = await _reservationRepo.GetActiveReservationByUserAndBookAsync(userId, bookId);
            if (existingReservation != null)
            {
                return BadRequest(new { 
                    success = false, 
                    message = "You already have an active reservation for this book",
                    reservationId = existingReservation.Id,
                    status = existingReservation.Status.ToString(),
                    queuePosition = existingReservation.QueuePosition
                });
            }

            // Check if user already has this book on loan
            var activeLoans = await _loanRepo.GetAllLoansAsync();
            var userActiveLoan = activeLoans.FirstOrDefault(l => 
                l.UserId == userId && 
                l.BookId == bookId && 
                !l.ReturnDate.HasValue);
            
            if (userActiveLoan != null)
            {
                return BadRequest(new { 
                    success = false, 
                    message = "You already have this book on loan",
                    dueDate = userActiveLoan.DueDate
                });
            }

            // Check maximum active reservations (limit to 5)
            var userReservations = await _reservationRepo.GetReservationsByUserIdAsync(userId);
            var activeReservationsCount = userReservations.Count(r => 
                r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Ready);
            
            if (activeReservationsCount >= 5)
            {
                return BadRequest(new { 
                    success = false, 
                    message = "You have reached the maximum number of active reservations (5). Please cancel one before making a new reservation."
                });
            }

            // Create reservation
            var reservation = new Reservation
            {
                BookId = bookId,
                UserId = userId,
                ReservationDate = DateTime.Now,
                Status = ReservationStatus.Pending
            };

            await _reservationRepo.AddReservationAsync(reservation);

            // Get updated queue position
            var queuePosition = await _reservationRepo.GetQueuePositionAsync(bookId, reservation.Id);
            reservation.QueuePosition = queuePosition;

                return Ok(new
                {
                    success = true,
                    message = book.IsAvailable 
                        ? "Book reserved successfully! It's ready for pickup." 
                        : $"Book reserved successfully! You are position #{queuePosition} in the queue.",
                reservation = new
                {
                    id = reservation.Id,
                    bookId = reservation.BookId,
                    bookTitle = book.Title,
                    status = reservation.Status.ToString(),
                    queuePosition = reservation.QueuePosition,
                    expirationDate = reservation.ExpirationDate,
                    isBookAvailable = book.IsAvailable
                }
            });
        }

        [HttpDelete("cancel/{id}")]
        public async Task<IActionResult> CancelReservation(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var reservation = await _reservationRepo.GetReservationByIdAsync(id);

            if (reservation == null)
            {
                return NotFound(new { success = false, message = "Reservation not found" });
            }

            // Only allow user to cancel their own reservation (or admin)
            if (reservation.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            await _reservationRepo.DeleteReservationAsync(id);

            return Ok(new
            {
                success = true,
                message = "Reservation cancelled successfully"
            });
        }

        [HttpGet("my-reservations")]
        public async Task<IActionResult> GetMyReservations()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { success = false, message = "User not authenticated" });
            }
            var reservations = await _reservationRepo.GetReservationsByUserIdAsync(userId);

            return Ok(new
            {
                success = true,
                reservations = reservations.Select(r => new
                {
                    id = r.Id,
                    bookId = r.BookId,
                    bookTitle = r.Book?.Title,
                    authorName = r.Book?.Author?.FullName,
                    status = r.Status.ToString(),
                    queuePosition = r.QueuePosition,
                    reservationDate = r.ReservationDate,
                    expirationDate = r.ExpirationDate,
                    notificationSentDate = r.NotificationSentDate
                })
            });
        }

        [HttpGet("book/{bookId}/queue")]
        public async Task<IActionResult> GetBookQueue(int bookId)
        {
            var reservations = await _reservationRepo.GetReservationsByBookIdAsync(bookId);
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            return Ok(new
            {
                success = true,
                queue = reservations.Select(r => new
                {
                    id = r.Id,
                    userId = r.UserId,
                    userName = r.User?.UserName,
                    isCurrentUser = r.UserId == userId,
                    status = r.Status.ToString(),
                    queuePosition = r.QueuePosition,
                    reservationDate = r.ReservationDate
                })
            });
        }
    }
}

