using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class Author
    {
        // Cle primaire
        public int Id { get; set; }

        // Nom complet de l'auteur (obligatoire, longueur limitee)
        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Country { get; set; } // Pays d'origine (optionnel)

        // Liste des livres ecrits par cet auteur
        public ICollection<Book> Books { get; set; } = new List<Book>();
    }
}
