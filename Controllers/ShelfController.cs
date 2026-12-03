using LibraryManagementEF.Data;
using LibraryManagementEF.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementEF.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ShelfController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ShelfController(ApplicationDbContext context)
        {
            _context = context;
        }

        // All signed-in users can view shelves.
        public IActionResult Index()
        {
            var shelves = _context.Shelves
                .Include(s => s.Books)
                    .ThenInclude(b => b.Title)
                .AsNoTracking()
                .OrderBy(s => s.ShelfCode)
                .ToList();

            return View(shelves);
        }

        // All signed-in users can view the books stored on a shelf.
        public IActionResult Details(int id)
        {
            var shelf = _context.Shelves
                .Include(s => s.Books)
                    .ThenInclude(b => b.Title)
                .AsNoTracking()
                .FirstOrDefault(s => s.ShelfId == id);

            if (shelf == null)
            {
                return NotFound();
            }

            return View(shelf);
        }

        // Only Admin can add shelves.
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult AddShelf()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddShelf(Shelf shelf)
        {
            shelf.ShelfCode = shelf.ShelfCode?.Trim() ?? string.Empty;
            shelf.Description = shelf.Description?.Trim();

            if (!ModelState.IsValid)
            {
                return View(shelf);
            }

            bool exists = await _context.Shelves
                .AnyAsync(s => s.ShelfCode == shelf.ShelfCode);

            if (exists)
            {
                ModelState.AddModelError(nameof(Shelf.ShelfCode), "Shelf already exists.");
                return View(shelf);
            }

            _context.Shelves.Add(shelf);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Shelf added successfully.";
            return RedirectToAction(nameof(Index));
        }

        // Only Admin can edit shelves.
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> EditShelf(int id)
        {
            var shelf = await _context.Shelves.FindAsync(id);

            if (shelf == null)
            {
                return NotFound();
            }

            ViewBag.CurrentBookCount = await _context.Books.CountAsync(b => b.ShelfId == id);
            return View(shelf);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditShelf(Shelf shelf)
        {
            shelf.ShelfCode = shelf.ShelfCode?.Trim() ?? string.Empty;
            shelf.Description = shelf.Description?.Trim();

            int currentBookCount = await _context.Books
                .CountAsync(b => b.ShelfId == shelf.ShelfId);

            if (shelf.Capacity < currentBookCount)
            {
                ModelState.AddModelError(
                    nameof(Shelf.Capacity),
                    $"Capacity cannot be less than the {currentBookCount} book(s) currently stored on this shelf.");
            }

            bool codeExists = await _context.Shelves
                .AnyAsync(s => s.ShelfCode == shelf.ShelfCode && s.ShelfId != shelf.ShelfId);

            if (codeExists)
            {
                ModelState.AddModelError(nameof(Shelf.ShelfCode), "Another shelf already uses this code.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CurrentBookCount = currentBookCount;
                return View(shelf);
            }

            var existingShelf = await _context.Shelves.FindAsync(shelf.ShelfId);

            if (existingShelf == null)
            {
                return NotFound();
            }

            existingShelf.ShelfCode = shelf.ShelfCode;
            existingShelf.Description = shelf.Description;
            existingShelf.Capacity = shelf.Capacity;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Shelf updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // Only Admin can delete shelves.
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> DeleteShelf(int id)
        {
            var shelf = await _context.Shelves
                .Include(s => s.Books)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.ShelfId == id);

            if (shelf == null)
            {
                return NotFound();
            }

            return View(shelf);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteShelf(Shelf shelf)
        {
            var shelfToDelete = await _context.Shelves
                .Include(s => s.Books)
                .FirstOrDefaultAsync(s => s.ShelfId == shelf.ShelfId);

            if (shelfToDelete == null)
            {
                return NotFound();
            }

            if (shelfToDelete.Books.Any())
            {
                TempData["Error"] =
                    "Cannot delete this shelf because books are still assigned to it. Move the books to another shelf first.";

                return RedirectToAction(nameof(Index));
            }

            _context.Shelves.Remove(shelfToDelete);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Shelf deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
