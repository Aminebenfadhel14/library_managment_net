using System.Threading.Tasks;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace LibraryManagementSystem.Controllers
{
    public class AuthorsController : Controller
    {
        private readonly IAuthorRepository _repository;
        public AuthorsController(IAuthorRepository repository) { _repository = repository; }

        [AllowAnonymous]
        public async Task<IActionResult> Index() => View(await _repository.GetAllAuthorsAsync());

        [Authorize(Roles = "Admin")]
        public IActionResult Create() => View();

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Author author)
        {
            if (ModelState.IsValid) { await _repository.AddAuthorAsync(author); return RedirectToAction(nameof(Index)); }
            return View(author);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var author = await _repository.GetAuthorByIdAsync(id);
            if (author == null) return NotFound();
            return View(author);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Author author)
        {
            if (ModelState.IsValid) { await _repository.UpdateAuthorAsync(author); return RedirectToAction(nameof(Index)); }
            return View(author);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var author = await _repository.GetAuthorByIdAsync(id);
            if (author == null) return NotFound();
            return View(author);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _repository.DeleteAuthorAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}

