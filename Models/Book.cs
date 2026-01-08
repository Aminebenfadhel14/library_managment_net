using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementSystem.Models
{
    public class Book
    {
        // Cle primaire
        public int Id { get; set; }

        // Titre obligatoire avec longueur maximale
        [Required, StringLength(150)]
        public string Title { get; set; } = string.Empty;

        // FK vers l'auteur
        public int AuthorId { get; set; }

        [ForeignKey("AuthorId")]
        public Author? Author { get; set; }

        [StringLength(50)]
        public string? Genre { get; set; } // Ex: Action, Fantasy, Sci-Fi...

        [StringLength(50)]
        public string? Language { get; set; } // Ex: English, French, Spanish

        // Disponibilite actuelle
        public bool IsAvailable { get; set; } = true;

        // Relations de navigation
        public ICollection<Loan> Loans { get; set; } = new List<Loan>();
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}

