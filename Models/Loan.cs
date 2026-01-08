using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    public class Loan
    {
        // Cle primaire
        public int Id { get; set; }

        // Livre emprunte
        public int BookId { get; set; }
        [ForeignKey("BookId")]
        public Book? Book { get; set; }

        // Emprunteur (utilisateur Identity)
        public string UserId { get; set; } = string.Empty;
        [ForeignKey("UserId")]
        public ApplicationUser? User { get; set; }

        // Dates de suivi
        public DateTime LoanDate { get; set; } = DateTime.Now;

        public DateTime DueDate { get; set; } // Date limite de retour

        public DateTime? ReturnDate { get; set; } // Renseigne quand le livre est rendu

        [Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; } = 5.00m; // Tarif applique par emprunt

        // Lien optionnel avec une reservation a l'origine du pret
        public int? ReservationId { get; set; }
        [ForeignKey("ReservationId")]
        public Reservation? Reservation { get; set; }
    }
}

