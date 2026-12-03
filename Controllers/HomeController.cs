using LibraryManagementEF.Data;
using LibraryManagementEF.Helpers;
using LibraryManagementEF.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Security.Claims;

namespace LibraryManagementEF.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            ViewBag.TotalBooks = _context.Books.Count();

            ViewBag.AvailableBooks = _context.Books
                .Count(x => x.IsAvailable);

            var storedCategories = _context.Books
                .AsNoTracking()
                .Select(b => b.Title.Category)
                .ToList();

            var categoryCounts =
                BookCategoryCatalog.CreateCounts(storedCategories);

            ViewBag.CategoryLabels =
                BookCategoryCatalog.All.ToList();

            ViewBag.CategoryData =
                BookCategoryCatalog.All
                    .Select(category => categoryCounts[category])
                    .ToList();

            ViewBag.Available = ViewBag.AvailableBooks;

            // Library Status is always system-wide.
            ViewBag.Borrowed = _context.Books
                .Count(x => !x.IsAvailable);


            // =========================
            // ADMIN / LIBRARIAN
            // =========================
            if (User.IsInRole("Admin"))
            {
                ViewBag.TotalMembers =
                    _context.Members.Count();

                ViewBag.BorrowedBooks =
                    _context.BorrowRecords
                        .Count(x => x.ReturnDate == null);

                ViewBag.TotalFine =
                    _context.BorrowRecords
                        .Where(x => !x.IsFinePaid)
                        .Sum(x => (decimal?)x.Fine) ?? 0;

                ViewBag.DueToday =
                    _context.BorrowRecords
                        .Count(x =>
                            x.ReturnDate == null &&
                            x.DueDate >= DateTime.Today &&
                            x.DueDate < DateTime.Today.AddDays(1));

                ViewBag.RecentBorrows =
                    _context.BorrowRecords
                        .Include(x => x.Member)
                        .Include(x => x.Book)
                            .ThenInclude(x => x.Title)
                        .OrderByDescending(x => x.BorrowDate)
                        .Take(5)
                        .ToList();

                // Not used for Admin
                ViewBag.MyPaidFines = 0m;
                ViewBag.MyDueFines = 0m;
            }


            // =========================
            // MEMBER / USER
            // =========================
            else
            {
                var userId =
                    User.FindFirstValue(
                        ClaimTypes.NameIdentifier);

                var member =
                    _context.Members
                        .FirstOrDefault(
                            m => m.UserId == userId);

                if (member != null)
                {
                    ViewBag.BorrowedBooks =
                        _context.BorrowRecords
                            .Count(x =>
                                x.MemberId == member.MemberId &&
                                x.ReturnDate == null);

                    ViewBag.MyHistoryCount =
                        _context.BorrowRecords
                            .Count(x =>
                                x.MemberId == member.MemberId);


                    // =========================
                    // MY FINES
                    // =========================

                    ViewBag.MyPaidFines =
                        _context.BorrowRecords
                            .Where(x =>
                                x.MemberId == member.MemberId &&
                                x.IsFinePaid)
                            .Sum(x => (decimal?)x.Fine) ?? 0m;


                    ViewBag.MyDueFines =
                        _context.BorrowRecords
                            .Where(x =>
                                x.MemberId == member.MemberId &&
                                !x.IsFinePaid)
                            .Sum(x => (decimal?)x.Fine) ?? 0m;


                    ViewBag.RecentBorrows =
                        _context.BorrowRecords
                            .Include(x => x.Book)
                                .ThenInclude(x => x.Title)
                            .Where(x =>
                                x.MemberId == member.MemberId)
                            .OrderByDescending(x =>
                                x.BorrowDate)
                            .Take(5)
                            .ToList();
                }
                else
                {
                    ViewBag.BorrowedBooks = 0;
                    ViewBag.MyHistoryCount = 0;

                    ViewBag.MyPaidFines = 0m;
                    ViewBag.MyDueFines = 0m;

                    ViewBag.RecentBorrows =
                        new List<BorrowRecord>();
                }

                ViewBag.TotalMembers = 0;
                ViewBag.TotalFine = 0;
                ViewBag.DueToday = 0;
            }


            return View();
        }

        [AllowAnonymous]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ??
                            HttpContext.TraceIdentifier
            });
        }
    }
}