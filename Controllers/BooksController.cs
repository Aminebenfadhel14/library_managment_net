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

        public BooksController(IBookRepository bookRepo, IAuthorRepository authorRepo)
        {
            _bookRepo = bookRepo;
            _authorRepo = authorRepo;
        }

        // List available to anonymous users with optional genre filter
        [AllowAnonymous]
        public async Task<IActionResult> Index(string genre)
        {
            var books = await _bookRepo.GetAllBooksAsync();
            
            // Filter by genre if provided
            if (!string.IsNullOrEmpty(genre))
            {
                books = books.Where(b => b.Genre == genre).ToList();
            }
            
            return View(books);
        }

        // Creation only for Admins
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
            ViewBag.Authors = new SelectList(await _authorRepo.GetAllAuthorsAsync(), "Id", "FullName", book.AuthorId);
            return View(book);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var book = await _bookRepo.GetBookByIdAsync(id);
            if (book == null) return NotFound();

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
