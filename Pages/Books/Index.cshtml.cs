using Microsoft.AspNetCore.Mvc.RazorPages;
using LibraryManagementSystem.Repositories;
using System.Collections.Generic;
using System.Threading.Tasks;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagementSystem.Pages.Books
{
    public class IndexModel : PageModel
    {
        private readonly IBookRepository _bookRepo;

        public IndexModel(IBookRepository bookRepo)
        {
            _bookRepo = bookRepo;
        }

        public List<Book> Books { get; set; } = new();

        public async Task OnGetAsync(string genre)
        {
            var books = await _bookRepo.GetAllBooksAsync();
            if (!string.IsNullOrEmpty(genre))
            {
                Books = books.Where(b => b.Genre == genre).ToList();
            }
            else
            {
                Books = books.ToList();
            }
        }
    }
}
