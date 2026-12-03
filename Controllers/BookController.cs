using LibraryManagementEF.Data;
using LibraryManagementEF.Helpers;
using LibraryManagementEF.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using X.PagedList;
using X.PagedList.Extensions;

namespace LibraryManagementEF.Controllers
{
    [Authorize]
    public class BookController : Controller
    {
        private readonly ApplicationDbContext _context;


        public BookController(ApplicationDbContext context)
        {
            _context = context;
        }



        // =====================================
        // Book Copies List
        // =====================================

        public IActionResult Index(string? search, int? page)
        {

            var books = _context.Books
                .Include(b => b.Title)
                .Include(b => b.Shelf)
                .AsNoTracking()
                .AsQueryable();



            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();


                books = books.Where(b =>
                    b.Title.TitleName.Contains(search) ||
                    b.Title.Author.Contains(search) ||
                    b.Title.Category.Contains(search) ||
                    (b.Shelf != null && b.Shelf.ShelfCode.Contains(search))
                );
            }



            books = books
                .OrderBy(b => b.Title.TitleName)
                .ThenBy(b => b.BookId);



            int pageSize = 10;

            int pageNumber = page ?? 1;



            return View(
                books.ToPagedList(
                    pageNumber,
                    pageSize
                )
            );

        }





        // =====================================
        // Add Book Copy GET
        // =====================================


        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult AddBook()
        {
            LoadAddBookLookups();

            return View();
        }




        // =====================================
        // Add Book Copy POST
        // Supports an existing title OR a new
        // title selected from smart search/manual entry.
        // =====================================


        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddBook(
            Book book,
            bool createNewTitle,
            string? newTitleName,
            string? newAuthor,
            string? newIsbn,
            string? newCategory,
            string? newCoverImage)
        {
            // Navigation properties are populated by EF after the foreign keys are resolved.
            ModelState.Remove(nameof(Book.Title));
            ModelState.Remove(nameof(Book.Shelf));
            ModelState.Remove(nameof(Book.BorrowRecords));

            Title? titleToCreate = null;
            var reusedExistingTitle = false;

            if (createNewTitle)
            {
                // TitleId is intentionally empty when Smart Search/manual entry
                // is creating a new title. Remove the binder/Required error so
                // this mode does not incorrectly require an existing title.
                ModelState.Remove(nameof(Book.TitleId));

                newTitleName = newTitleName?.Trim();
                newAuthor = newAuthor?.Trim();
                newCategory = newCategory?.Trim();
                newIsbn = NormalizeIsbn(newIsbn);
                newCoverImage = newCoverImage?.Trim();

                if (string.IsNullOrWhiteSpace(newTitleName))
                    ModelState.AddModelError("NewTitleName", "Book title is required.");
                else if (newTitleName.Length > 100)
                    ModelState.AddModelError("NewTitleName", "Title cannot exceed 100 characters.");

                if (string.IsNullOrWhiteSpace(newAuthor))
                    ModelState.AddModelError("NewAuthor", "Author name is required.");
                else if (newAuthor.Length > 100)
                    ModelState.AddModelError("NewAuthor", "Author name cannot exceed 100 characters.");

                if (string.IsNullOrWhiteSpace(newIsbn))
                    ModelState.AddModelError("NewIsbn", "ISBN is required. Enter it manually if the lookup did not provide one.");
                else if (newIsbn.Length > 20)
                    ModelState.AddModelError("NewIsbn", "ISBN cannot exceed 20 characters.");

                if (string.IsNullOrWhiteSpace(newCategory))
                    ModelState.AddModelError("NewCategory", "Category is required.");
                else if (!BookCategoryCatalog.IsKnown(newCategory))
                    ModelState.AddModelError("NewCategory", "Please select one of the supported book categories.");
                else
                    newCategory = BookCategoryCatalog.Normalize(newCategory);

                if (ModelState.IsValid)
                {
                    // ISBN uniquely identifies a title/edition in this system.
                    // Normalize both sides so hyphens/spaces do not create duplicates.
                    var existingTitle = _context.Titles
                        .AsNoTracking()
                        .AsEnumerable()
                        .FirstOrDefault(t =>
                            NormalizeIsbn(t.ISBN) == newIsbn);

                    if (existingTitle != null)
                    {
                        book.TitleId = existingTitle.TitleId;
                        reusedExistingTitle = true;
                    }
                    else
                    {
                        titleToCreate = new Title
                        {
                            TitleName = newTitleName,
                            Author = newAuthor,
                            ISBN = newIsbn,
                            Category = newCategory,
                            CoverImage = string.IsNullOrWhiteSpace(newCoverImage)
                                ? null
                                : newCoverImage
                        };
                    }
                }
            }
            else
            {
                if (book.TitleId <= 0)
                {
                    ModelState.AddModelError(
                        nameof(Book.TitleId),
                        "Select an existing title, search for a book, or enter a new title manually.");
                }
                else if (!_context.Titles.Any(t => t.TitleId == book.TitleId))
                {
                    ModelState.AddModelError(
                        nameof(Book.TitleId),
                        "The selected book title no longer exists. Please select it again.");
                }
            }

            Shelf? selectedShelf = null;

            if (!book.ShelfId.HasValue)
            {
                ModelState.AddModelError(
                    nameof(Book.ShelfId),
                    "Please select a valid shelf.");
            }
            else
            {
                selectedShelf = _context.Shelves
                    .AsNoTracking()
                    .FirstOrDefault(s => s.ShelfId == book.ShelfId.Value);

                if (selectedShelf == null)
                {
                    ModelState.AddModelError(
                        nameof(Book.ShelfId),
                        "Please select a valid shelf.");
                }
                else
                {
                    int usedCapacity = _context.Books
                        .Count(b => b.ShelfId == selectedShelf.ShelfId);

                    if (usedCapacity >= selectedShelf.Capacity)
                    {
                        ModelState.AddModelError(
                            nameof(Book.ShelfId),
                            $"Shelf {selectedShelf.ShelfCode} is full. Please choose another shelf.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                LoadAddBookLookups();

                ViewBag.CreateNewTitle = createNewTitle;
                ViewBag.NewTitleName = newTitleName;
                ViewBag.NewAuthor = newAuthor;
                ViewBag.NewIsbn = newIsbn;
                ViewBag.NewCategory = newCategory;
                ViewBag.NewCoverImage = newCoverImage;

                return View(book);
            }

            if (titleToCreate != null)
            {
                _context.Titles.Add(titleToCreate);
                book.Title = titleToCreate;
            }

            book.IsAvailable = true;

            _context.Books.Add(book);
            _context.SaveChanges();

            if (titleToCreate != null)
            {
                TempData["Success"] =
                    "New title created and book copy added successfully!";
            }
            else if (reusedExistingTitle)
            {
                TempData["Success"] =
                    "That ISBN already existed, so the existing title was reused and a new copy was added.";
            }
            else
            {
                TempData["Success"] =
                    "Book copy added successfully!";
            }

            return RedirectToAction(nameof(Index));
        }



        private void LoadAddBookLookups()
        {
            ViewBag.Titles = _context.Titles
                .AsNoTracking()
                .OrderBy(t => t.TitleName)
                .ToList();

            ViewBag.Shelves = _context.Shelves
                .AsNoTracking()
                .OrderBy(s => s.ShelfCode)
                .ToList();

            ViewBag.Categories = BookCategoryCatalog.All.ToList();
        }



        private static string NormalizeIsbn(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            return new string(value
                .Where(c => char.IsDigit(c) || c == 'X' || c == 'x')
                .Select(char.ToUpperInvariant)
                .ToArray());
        }



        // =====================================
        // Edit Book Copy GET
        // =====================================


        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult EditBook(int id)
        {

            var book =
                _context.Books
                .Include(b => b.Title)
                .Include(b => b.Shelf)
                .FirstOrDefault(b => b.BookId == id);



            if (book == null)
                return NotFound();



            ViewBag.Titles =
                _context.Titles
                .OrderBy(t => t.TitleName)
                .ToList();



            ViewBag.Shelves =
                _context.Shelves
                .OrderBy(s => s.ShelfCode)
                .ToList();



            return View(book);

        }






        // =====================================
        // Edit Book Copy POST
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditBook(Book book)
        {
            // Navigation properties are not posted by the edit form.
            ModelState.Remove(nameof(Book.Title));
            ModelState.Remove(nameof(Book.Shelf));
            ModelState.Remove(nameof(Book.BorrowRecords));

            var existing = _context.Books
                .FirstOrDefault(b => b.BookId == book.BookId);

            if (existing == null)
                return NotFound();

            if (book.TitleId <= 0 ||
                !_context.Titles.Any(t => t.TitleId == book.TitleId))
            {
                ModelState.AddModelError(
                    nameof(Book.TitleId),
                    "Please select a valid book title.");
            }

            Shelf? selectedShelf = null;

            if (!book.ShelfId.HasValue)
            {
                ModelState.AddModelError(
                    nameof(Book.ShelfId),
                    "Please select a valid shelf.");
            }
            else
            {
                selectedShelf = _context.Shelves
                    .AsNoTracking()
                    .FirstOrDefault(s => s.ShelfId == book.ShelfId.Value);

                if (selectedShelf == null)
                {
                    ModelState.AddModelError(
                        nameof(Book.ShelfId),
                        "Please select a valid shelf.");
                }
                else if (existing.ShelfId != selectedShelf.ShelfId)
                {
                    int usedCapacity = _context.Books
                        .Count(b => b.ShelfId == selectedShelf.ShelfId);

                    if (usedCapacity >= selectedShelf.Capacity)
                    {
                        ModelState.AddModelError(
                            nameof(Book.ShelfId),
                            $"Shelf {selectedShelf.ShelfCode} is full. Please choose another shelf.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Titles = _context.Titles
                    .OrderBy(t => t.TitleName)
                    .ToList();

                ViewBag.Shelves = _context.Shelves
                    .OrderBy(s => s.ShelfCode)
                    .ToList();

                return View(book);
            }

            existing.TitleId = book.TitleId;
            existing.ShelfId = book.ShelfId;

            _context.SaveChanges();

            TempData["Success"] =
                "Book copy updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // =====================================
        // Book Copy Details
        // =====================================

        public IActionResult Details(int id)
        {

            var book =
                _context.Books

                .Include(b => b.Title)

                .Include(b => b.Shelf)

                .Include(b => b.BorrowRecords)
                    .ThenInclude(br => br.Member)

                .AsNoTracking()

                .FirstOrDefault(
                    b => b.BookId == id);



            if (book == null)
            {
                return NotFound();
            }



            return View(book);

        }







        // =====================================
        // Delete Book Copy Confirmation
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult DeleteBook(int id)
        {

            var book =
                _context.Books

                .Include(b => b.Title)

                .Include(b => b.Shelf)

                .FirstOrDefault(
                    b => b.BookId == id);



            if (book == null)
            {
                return NotFound();
            }



            return View(book);

        }







        // =====================================
        // Delete Book Copy
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteBook(Book book)
        {


            var existing =
                _context.Books
                .FirstOrDefault(
                    b => b.BookId == book.BookId);



            if (existing == null)
            {
                return NotFound();
            }



            if (!existing.IsAvailable)
            {
                TempData["Error"] =
                    "Cannot delete a borrowed book copy.";

                return RedirectToAction(nameof(Index));
            }

            bool hasBorrowHistory = _context.BorrowRecords
                .Any(br => br.BookId == existing.BookId);

            if (hasBorrowHistory)
            {
                TempData["Error"] =
                    "Cannot delete this book copy because borrowing history exists.";

                return RedirectToAction(nameof(Index));
            }

            _context.Books.Remove(existing);


            _context.SaveChanges();



            TempData["Success"] =
                "Book copy deleted successfully!";



            return RedirectToAction(
                nameof(Index));

        }

    }
}