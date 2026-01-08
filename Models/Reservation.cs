using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    public class Reservation
    {
        // Cle primaire
        public int Id { get; set; }

        // Livre reserve
        public int BookId { get; set; }
        [ForeignKey("BookId")]
        public Book? Book { get; set; }

        // Utilisateur ayant reserve
        public string UserId { get; set; } = string.Empty;
        [ForeignKey("UserId")]
        public ApplicationUser? User { get; set; }

        // Dates de suivi
        public DateTime ReservationDate { get; set; } = DateTime.Now;

        public DateTime? ExpirationDate { get; set; } // Date de fin si non retire

        // Etat de la reservation
        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        public int QueuePosition { get; set; } = 1; // Position dans la file d'attente

        public DateTime? NotificationSentDate { get; set; } // Quand l'utilisateur a ete notifie
    }

    public enum ReservationStatus
    {
        Pending,      // En attente que le livre soit disponible
        Ready,        // Livre disponible, en attente de retrait
        Completed,    // Convertie en pret
        Expired,      // Expiree faute de retrait
        Cancelled     // Annulee par l'utilisateur
    }
}

