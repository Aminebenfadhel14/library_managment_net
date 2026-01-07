using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    public class Reservation
    {
        public int Id { get; set; }

        public int BookId { get; set; }
        [ForeignKey("BookId")]
        public Book? Book { get; set; }

        public string UserId { get; set; } = string.Empty;
        [ForeignKey("UserId")]
        public ApplicationUser? User { get; set; }

        public DateTime ReservationDate { get; set; } = DateTime.Now;

        public DateTime? ExpirationDate { get; set; } // When reservation expires if not claimed

        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        public int QueuePosition { get; set; } = 1; // Position in waiting queue

        public DateTime? NotificationSentDate { get; set; } // When user was notified book is available
    }

    public enum ReservationStatus
    {
        Pending,      // Waiting for book to become available
        Ready,        // Book is available, waiting for pickup
        Completed,    // Reservation converted to loan
        Expired,      // Reservation expired
        Cancelled     // User cancelled reservation
    }
}

