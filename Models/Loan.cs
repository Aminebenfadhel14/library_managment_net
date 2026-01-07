using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    public class Loan
    {
        public int Id { get; set; }

        public int BookId { get; set; }
        [ForeignKey("BookId")]
        public Book? Book { get; set; }

        public string UserId { get; set; } = string.Empty;
        [ForeignKey("UserId")]
        public ApplicationUser? User { get; set; }

        public DateTime LoanDate { get; set; } = DateTime.Now;

        public DateTime DueDate { get; set; } // When book should be returned

        public DateTime? ReturnDate { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; } = 5.00m; // Default 5 dinars per book

        public int? ReservationId { get; set; } // Link to reservation if loan came from reservation
        [ForeignKey("ReservationId")]
        public Reservation? Reservation { get; set; }
    }
}

