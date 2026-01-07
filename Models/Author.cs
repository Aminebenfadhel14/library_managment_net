using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class Author
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Country { get; set; } // Country of origin

        // Navigation property
        public ICollection<Book> Books { get; set; } = new List<Book>();
    }
}
