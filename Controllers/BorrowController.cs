using LibraryManagementEF.Data;
using LibraryManagementEF.Models;
using LibraryManagementEF.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LibraryManagementEF.Controllers
{
    [Authorize]
    public class BorrowController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;

        public BorrowController(
            ApplicationDbContext context,
            EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // ===========================
        // Display Borrow Book Form
        // ===========================

        [HttpGet]
        public async Task<IActionResult> BorrowBook(int? id)
        {
            var books = await _context.Books
                .Include(b => b.Title)
                .Where(b => b.IsAvailable)
                .OrderBy(b => b.Title.Category)
                .ThenBy(b => b.Title.TitleName)
                .ToListAsync();

            var model = new BorrowRecord
            {
                BorrowDate = DateTime.Today,
                DueDate = DateTime.Today.AddDays(14)
            };

            ViewBag.Categories = books
                .Select(b => b.Title.Category)
                .Distinct()
                .ToList();

            ViewBag.Books = books;

            // Remember selected book when coming from Books page
            ViewBag.SelectedBookId = id;

            if (id.HasValue)
            {
                var selectedBook = books
                    .FirstOrDefault(b => b.BookId == id.Value);

                if (selectedBook == null)
                {
                    TempData["Error"] =
                        "The selected book is not available.";

                    return RedirectToAction(nameof(BorrowBook));
                }

                // Set the selected book in the model too
                model.BookId = id.Value;
            }

            if (User.IsInRole("Admin"))
            {
                ViewBag.Members = new SelectList(
                    await _context.Members
                        .OrderBy(m => m.Name)
                        .ToListAsync(),
                    "MemberId",
                    "Name");
            }
            else
            {
                var userId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                var member = await _context.Members
                    .FirstOrDefaultAsync(
                        m => m.UserId == userId);

                if (member == null)
                {
                    TempData["Error"] =
                        "Your member account was not found.";

                    return RedirectToAction(
                        "Index",
                        "Home");
                }

                ViewBag.CurrentMember = member;
            }

            return View(model);
        }

        // ===========================
        // Save Borrow Record
        // ===========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BorrowBook(
    BorrowRecord borrowRecord)
        {
            // Navigation properties are loaded by EF.
            // They are not posted by the form.
            ModelState.Remove(nameof(BorrowRecord.Book));
            ModelState.Remove(nameof(BorrowRecord.Member));

            // Borrow Date must always be controlled by the server.
            ModelState.Remove(nameof(BorrowRecord.BorrowDate));

            borrowRecord.BorrowDate = DateTime.Today;


            // =====================================
            // MEMBER / USER
            // =====================================

            if (!User.IsInRole("Admin"))
            {
                var userId =
                    User.FindFirstValue(
                        ClaimTypes.NameIdentifier);

                var member =
                    await _context.Members
                        .FirstOrDefaultAsync(
                            m => m.UserId == userId);

                if (member == null)
                {
                    TempData["Error"] =
                        "Member account not found.";

                    return RedirectToAction(
                        "Index",
                        "Home");
                }


                // Automatically use the logged-in member.
                borrowRecord.MemberId =
                    member.MemberId;


                // Member cannot change Due Date.
                // Always exactly 14 days from Borrow Date.
                ModelState.Remove(
                    nameof(BorrowRecord.DueDate));

                borrowRecord.DueDate =
                    borrowRecord.BorrowDate.AddDays(14);
            }


            // =====================================
            // ADMIN / LIBRARIAN
            // =====================================

            else
            {
                // Validate selected member.
                if (!borrowRecord.MemberId.HasValue ||
                    !await _context.Members.AnyAsync(
                        m =>
                            m.MemberId ==
                            borrowRecord.MemberId.Value))
                {
                    ModelState.AddModelError(
                        nameof(BorrowRecord.MemberId),
                        "Please select a valid member.");
                }


                // Librarian's selected Due Date is preserved.
                // If no date was supplied, use the normal
                // 14-day borrowing period.
                if (borrowRecord.DueDate == default)
                {
                    ModelState.Remove(
                        nameof(BorrowRecord.DueDate));

                    borrowRecord.DueDate =
                        borrowRecord.BorrowDate.AddDays(14);
                }


                // Do not allow a due date before today.
                if (borrowRecord.DueDate.Date <
                    borrowRecord.BorrowDate.Date)
                {
                    ModelState.AddModelError(
                        nameof(BorrowRecord.DueDate),
                        "Due date cannot be before the borrow date.");
                }
            }


            // =====================================
            // VALIDATION FAILED
            // =====================================

            if (!ModelState.IsValid)
            {
                var books =
                    await _context.Books
                        .Include(b => b.Title)
                        .Where(b => b.IsAvailable)
                        .OrderBy(b => b.Title.Category)
                        .ThenBy(b => b.Title.TitleName)
                        .ToListAsync();


                ViewBag.Books = books;


                ViewBag.Categories =
                    books
                        .Select(b => b.Title.Category)
                        .Distinct()
                        .ToList();


                ViewBag.SelectedBookId =
                    borrowRecord.BookId;


                // ADMIN
                if (User.IsInRole("Admin"))
                {
                    ViewBag.Members =
                        new SelectList(
                            await _context.Members
                                .OrderBy(m => m.Name)
                                .ToListAsync(),
                            "MemberId",
                            "Name",
                            borrowRecord.MemberId);
                }

                // MEMBER
                else
                {
                    var userId =
                        User.FindFirstValue(
                            ClaimTypes.NameIdentifier);

                    ViewBag.CurrentMember =
                        await _context.Members
                            .FirstOrDefaultAsync(
                                m => m.UserId == userId);
                }


                return View(borrowRecord);
            }


            // =====================================
            // FIND BOOK
            // =====================================

            var book =
                await _context.Books
                    .FirstOrDefaultAsync(
                        b =>
                            b.BookId ==
                            borrowRecord.BookId);


            if (book == null)
            {
                TempData["Error"] =
                    "Book not found.";

                return RedirectToAction(
                    nameof(BorrowBook));
            }


            // Make sure another user has not
            // borrowed the book already.
            if (!book.IsAvailable)
            {
                TempData["Error"] =
                    "This book is currently unavailable.";

                return RedirectToAction(
                    nameof(BorrowBook));
            }


            // =====================================
            // CREATE BORROW RECORD
            // =====================================

            borrowRecord.ReturnDate = null;

            borrowRecord.Fine = 0;

            borrowRecord.IsFinePaid = false;


            // Mark physical book as borrowed.
            book.IsAvailable = false;


            _context.BorrowRecords.Add(
                borrowRecord);


            await _context.SaveChangesAsync();


            TempData["Success"] =
                "Book borrowed successfully.";


            return RedirectToAction(
                nameof(BorrowList));
        }
        // ===========================
        // Borrow List
        // ===========================

        public async Task<IActionResult> BorrowList()
        {
            if (User.IsInRole("Admin"))
            {
                var records = await _context.BorrowRecords
                    .Include(b => b.Book)
                        .ThenInclude(b => b.Title)
                    .Include(b => b.Book)
                        .ThenInclude(b => b.Shelf)
                    .Include(b => b.Member)
                    .Where(b => b.ReturnDate == null)
                    .OrderByDescending(b => b.BorrowDate)
                    .ToListAsync();

                return View(records);
            }

            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

            var member = await _context.Members
                .FirstOrDefaultAsync(
                    m => m.UserId == userId);

            if (member == null)
            {
                return RedirectToAction(
                    "Index",
                    "Home");
            }

            var myBooks = await _context.BorrowRecords
                .Include(b => b.Book)
                    .ThenInclude(b => b.Title)
                .Include(b => b.Book)
                    .ThenInclude(b => b.Shelf)
                .Include(b => b.Member)
                .Where(b =>
                    b.MemberId == member.MemberId &&
                    b.ReturnDate == null)
                .OrderByDescending(b => b.BorrowDate)
                .ToListAsync();

            return View(myBooks);
        }

        // ===========================
        // Return Book
        // ===========================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ReturnBook(int id)
        {
            var record =
                _context.BorrowRecords
                .FirstOrDefault(
                    b => b.BorrowRecordId == id);

            if (record == null)
            {
                return NotFound();
            }

            if (record.ReturnDate != null)
            {
                TempData["Error"] =
                    "This book has already been returned.";

                return RedirectToAction(
                    nameof(BorrowList));
            }

            record.ReturnDate =
                DateTime.Now;

            if (record.ReturnDate.Value.Date >
                record.DueDate.Date)
            {
                int overdueDays =
                    (record.ReturnDate.Value.Date -
                     record.DueDate.Date).Days;

                record.Fine =
                    overdueDays * 50;
            }
            else
            {
                record.Fine = 0;
            }

            var book =
                _context.Books
                .FirstOrDefault(
                    b => b.BookId ==
                    record.BookId);

            if (book != null)
            {
                book.IsAvailable = true;
            }

            _context.SaveChanges();

            TempData["Success"] =
                "Book returned successfully!";

            return RedirectToAction(
                nameof(BorrowList));
        }

        // ===========================
        // History
        // ===========================

        public async Task<IActionResult> History()
        {
            // =========================
            // ADMIN
            // =========================

            if (User.IsInRole("Admin"))
            {
                var books =
                    await _context.Books

                    .Include(b => b.Title)

                    // Only load RETURNED borrowing records
                    .Include(b => b.BorrowRecords
                        .Where(br => br.ReturnDate != null))
                        .ThenInclude(br => br.Member)

                    // Do not show books that have no returned history
                    .Where(b =>
                        b.BorrowRecords.Any(
                            br => br.ReturnDate != null))

                    .OrderBy(
                        b => b.Title.TitleName)

                    .ToListAsync();


                // Sort history newest first
                foreach (var book in books)
                {
                    book.BorrowRecords =
                        book.BorrowRecords
                        .Where(br =>
                            br.ReturnDate != null)
                        .OrderByDescending(
                            br => br.ReturnDate)
                        .ToList();
                }


                return View(books);
            }


            // =========================
            // USER / MEMBER
            // =========================

            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier);


            var member =
                await _context.Members
                .FirstOrDefaultAsync(
                    m => m.UserId == userId);


            if (member == null)
            {
                TempData["Error"] =
                    "Member account not found.";

                return RedirectToAction(
                    "Index",
                    "Home");
            }


            var booksBorrowed =
                await _context.BorrowRecords

                // Only this member's RETURNED books
                .Where(x =>
                    x.MemberId == member.MemberId &&
                    x.ReturnDate != null)

                .Select(x => x.Book)

                .Distinct()

                .Include(b => b.Title)

                .Include(b => b.BorrowRecords)
                    .ThenInclude(br => br.Member)

                .OrderBy(
                    b => b.Title.TitleName)

                .ToListAsync();


            // Keep only this member's completed history
            foreach (var book in booksBorrowed)
            {
                book.BorrowRecords =
                    book.BorrowRecords

                    .Where(br =>
                        br.MemberId == member.MemberId &&
                        br.ReturnDate != null)

                    .OrderByDescending(
                        br => br.ReturnDate)

                    .ToList();
            }


            return View(booksBorrowed);
        }

        // ===========================
        // Book History
        // ===========================

        public async Task<IActionResult> BookHistory(int id)
        {
            var book =
                await _context.Books

                .Include(b => b.Title)

                .Include(b => b.BorrowRecords)
                    .ThenInclude(br => br.Member)

                .FirstOrDefaultAsync(
                    b => b.BookId == id);


            if (book == null)
            {
                return NotFound();
            }


            // =========================
            // MEMBER
            // =========================

            if (!User.IsInRole("Admin"))
            {
                var userId =
                    User.FindFirstValue(
                        ClaimTypes.NameIdentifier);


                var member =
                    await _context.Members
                    .FirstOrDefaultAsync(
                        m => m.UserId == userId);


                if (member == null)
                {
                    return RedirectToAction(
                        "Index",
                        "Home");
                }


                // Only this member's RETURNED records
                book.BorrowRecords =
                    book.BorrowRecords

                    .Where(x =>
                        x.MemberId == member.MemberId &&
                        x.ReturnDate != null)

                    .OrderByDescending(
                        x => x.ReturnDate)

                    .ToList();
            }

            // =========================
            // ADMIN
            // =========================
            else
            {
                // Admin also sees only completed history
                book.BorrowRecords =
                    book.BorrowRecords

                    .Where(x =>
                        x.ReturnDate != null)

                    .OrderByDescending(
                        x => x.ReturnDate)

                    .ToList();
            }


            return View(book);
        }
        // ===========================
        // Fine List
        // ===========================

        [Authorize(Roles = "Admin")]
        public IActionResult FineList()
        {
            var fines = _context.BorrowRecords
                .Include(b => b.Book)
                    .ThenInclude(b => b.Title)
                .Include(b => b.Member)
                .Where(b => b.Fine > 0)
                .OrderByDescending(b => b.Fine)
                .ToList();

            return View(fines);
        }

        // ===========================
        // Pay Fine
        // ===========================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PayFine(int id)
        {
            var record = _context.BorrowRecords
                .FirstOrDefault(x => x.BorrowRecordId == id);

            if (record == null)
            {
                return NotFound();
            }

            record.IsFinePaid = true;

            _context.SaveChanges();

            TempData["Success"] =
                "Fine paid successfully!";

            return RedirectToAction(nameof(FineList));
        }

        // ===========================
        // Send Reminder Emails
        // ===========================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SendReminderEmails()
        {
            var tomorrow = DateTime.Today.AddDays(1);

            var records = await _context.BorrowRecords
                .Include(x => x.Book)
                    .ThenInclude(x => x.Title)
                .Include(x => x.Member)
                .Where(x =>
                    x.ReturnDate == null &&
                    x.DueDate >= tomorrow &&
                    x.DueDate < tomorrow.AddDays(1))
                .ToListAsync();

            foreach (var record in records)
            {
                if (string.IsNullOrWhiteSpace(record.Member?.Email))
                    continue;

                string subject =
                    "📚 Library Reminder - Book Due Tomorrow";

                string body = $@"
<h2>Hello {record.Member.Name},</h2>

<p>This is a friendly reminder that your borrowed book is due <b>tomorrow</b>.</p>

<table border='1' cellpadding='8' cellspacing='0'>
<tr>
<td><b>Book</b></td>
<td>{record.Book?.Title?.TitleName}</td>
</tr>

<tr>
<td><b>Borrow Date</b></td>
<td>{record.BorrowDate:dd MMM yyyy}</td>
</tr>

<tr>
<td><b>Due Date</b></td>
<td>{record.DueDate:dd MMM yyyy}</td>
</tr>
</table>

<br/>

<p>Please return the book on or before the due date to avoid late fines.</p>

<br/>

<p>
Thank you,<br/>
<b>Library Management System</b>
</p>";

                await _emailService.SendEmailAsync(
                    record.Member.Email,
                    subject,
                    body);
            }

            TempData["Success"] =
                "Reminder emails sent successfully.";

            return RedirectToAction(nameof(BorrowList));
        }

        // ===========================
        // Due Books
        // ===========================

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DueBooks()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            var books = await _context.BorrowRecords
                .Include(x => x.Book)
                    .ThenInclude(x => x.Title)
                .Include(x => x.Member)
                .Where(x =>
                    x.ReturnDate == null &&
                    x.DueDate >= today &&
                    x.DueDate < tomorrow)
                .OrderBy(x => x.DueDate)
                .ToListAsync();

            return View(books);
        }


        //My Fines for the member to view their fines and fine history
        [Authorize(Roles = "User")]

        [HttpGet]
        public IActionResult MyFines()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var member = _context.Members
                .FirstOrDefault(m => m.UserId == userId);

            if (member == null)
            {
                TempData["Error"] =
                    "Your member account was not found.";

                return RedirectToAction(
                    "Index",
                    "Home");
            }

            var fines = _context.BorrowRecords
                .Include(x => x.Book)
                    .ThenInclude(x => x.Title)
                .Where(x =>
                    x.MemberId == member.MemberId &&
                    x.Fine > 0)
                .OrderByDescending(x => x.BorrowDate)
                .ToList();

            ViewBag.DueFines = fines
                .Where(x => !x.IsFinePaid)
                .ToList();

            ViewBag.FineHistory = fines
                .Where(x => x.IsFinePaid)
                .ToList();

            return View();
        }
    }
}