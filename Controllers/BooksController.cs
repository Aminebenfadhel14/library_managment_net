using System.Threading.Tasks;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace LibraryManagementSystem.Controllers
{
    public class BooksController : Controller
    {
        private readonly IBookRepository _bookRepo;
        private readonly IAuthorRepository _authorRepo;

        // Constructeur : on reçoit les dépôts livres/auteurs via injection
        public BooksController(IBookRepository bookRepo, IAuthorRepository authorRepo)
        {
            _bookRepo = bookRepo;
            _authorRepo = authorRepo;
        }

        // Liste publique des livres avec filtre par genre si fourni
        [AllowAnonymous]
        public async Task<IActionResult> Index(string genre)
        {
            var books = await _bookRepo.GetAllBooksAsync();
            
            // Filtrer par genre si paramètre renseigné
            if (!string.IsNullOrEmpty(genre))
            {
                books = books.Where(b => b.Genre == genre).ToList();
            }
            
            return View(books);
        }

        // Création (réservée Admin)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Authors = new SelectList(await _authorRepo.GetAllAuthorsAsync(), "Id", "FullName");
            return View();
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Book book)
        {
            if (ModelState.IsValid)
            {
                await _bookRepo.AddBookAsync(book);
                return RedirectToAction(nameof(Index));
            }
            // Si validation échoue, on réinjecte la liste des auteurs et on réaffiche
            ViewBag.Authors = new SelectList(await _authorRepo.GetAllAuthorsAsync(), "Id", "FullName", book.AuthorId);
            return View(book);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var book = await _bookRepo.GetBookByIdAsync(id);
            if (book == null) return NotFound();

            // Préparer la liste des auteurs pour le dropdown
            ViewBag.Authors = new SelectList(await _authorRepo.GetAllAuthorsAsync(), "Id", "FullName", book.AuthorId);
            return View(book);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Book book)
        {
            if (ModelState.IsValid)
            {
                await _bookRepo.UpdateBookAsync(book);
                return RedirectToAction(nameof(Index));
            }
            // Si validation échoue, on réinjecte la liste pour la vue
            ViewBag.Authors = new SelectList(await _authorRepo.GetAllAuthorsAsync(), "Id", "FullName", book.AuthorId);
            return View(book);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var book = await _bookRepo.GetBookByIdAsync(id);
            if (book == null) return NotFound();
            return View(book);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _bookRepo.DeleteBookAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}
