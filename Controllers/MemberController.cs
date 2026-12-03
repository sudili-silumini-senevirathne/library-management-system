using LibraryManagementEF.Data;
using LibraryManagementEF.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementEF.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MemberController : Controller
    {
        private readonly ApplicationDbContext _context;


        public MemberController(ApplicationDbContext context)
        {
            _context = context;
        }



        // ===============================
        // View Members
        // ===============================

        public IActionResult Index(string? search)
        {
            var members = _context.Members
                .AsNoTracking()
                .AsQueryable();



            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();


                members = members.Where(m =>
                    m.Name.ToLower().Contains(search) ||
                    (m.Email != null &&
                     m.Email.ToLower().Contains(search))
                );
            }



            return View(
                members
                .OrderBy(m => m.Name)
                .ToList()
            );
        }





        // ===============================
        // Member Details with Borrow History
        // ===============================

        public IActionResult Details(int id)
        {
            var member = _context.Members

                .Include(m => m.BorrowRecords)
                    .ThenInclude(b => b.Book)
                        .ThenInclude(b => b.Title)

                .AsNoTracking()

                .FirstOrDefault(m => m.MemberId == id);



            if (member == null)
            {
                return NotFound();
            }



            return View(member);
        }





        // ===============================
        // Add Member GET
        // ===============================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult AddMember()
        {
            return View();
        }





        // ===============================
        // Add Member POST
        // ===============================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddMember(Member member)
        {
            member.Name = member.Name?.Trim() ?? string.Empty;
            member.Phone = member.Phone?.Trim() ?? string.Empty;
            member.Email = member.Email?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(member.Email))
            {
                bool exists = _context.Members
                    .Any(m => m.Email == member.Email);


                if (exists)
                {
                    ModelState.AddModelError(
                        "Email",
                        "This email already exists.");
                }
            }



            if (!ModelState.IsValid)
            {
                return View(member);
            }



            _context.Members.Add(member);

            _context.SaveChanges();



            TempData["Success"] =
                "Member added successfully!";



            return RedirectToAction(nameof(Index));
        }





        // ===============================
        // Edit Member GET
        // ===============================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult EditMember(int id)
        {
            var member =
                _context.Members.Find(id);



            if (member == null)
            {
                return NotFound();
            }



            return View(member);
        }





        // ===============================
        // Edit Member POST
        // ===============================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditMember(Member member)
        {
            var existingMember = _context.Members
                .FirstOrDefault(m => m.MemberId == member.MemberId);

            if (existingMember == null)
            {
                return NotFound();
            }

            member.Name = member.Name?.Trim() ?? string.Empty;
            member.Phone = member.Phone?.Trim() ?? string.Empty;
            member.Email = member.Email?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(member.Email))
            {
                bool emailExists = _context.Members
                    .Any(m => m.Email == member.Email &&
                              m.MemberId != member.MemberId);

                if (emailExists)
                {
                    ModelState.AddModelError(
                        "Email",
                        "This email already exists.");
                }
            }

            if (!ModelState.IsValid)
            {
                return View(member);
            }

            // Update only editable profile fields. This preserves UserId so an
            // Identity-linked member does not lose their login relationship.
            existingMember.Name = member.Name;
            existingMember.Phone = member.Phone;
            existingMember.Email = member.Email;

            _context.SaveChanges();

            TempData["Success"] =
                "Member updated successfully!";

            return RedirectToAction(nameof(Index));
        }





        // ===============================
        // Delete Member GET
        // ===============================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult DeleteMember(int id)
        {
            var member =
                _context.Members.Find(id);



            if (member == null)
            {
                return NotFound();
            }



            return View(member);
        }





        // ===============================
        // Delete Member POST
        // ===============================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteMember(Member member)
        {

            var memberToDelete =
                _context.Members
                .FirstOrDefault(m =>
                    m.MemberId == member.MemberId);



            if (memberToDelete == null)
            {
                return NotFound();
            }





            bool hasBorrowRecords =
                _context.BorrowRecords
                .Any(b =>
                    b.MemberId == member.MemberId);



            if (hasBorrowRecords)
            {
                TempData["Error"] =
                    "Cannot delete this member because borrowing history exists.";

                return RedirectToAction(nameof(Index));
            }





            _context.Members.Remove(memberToDelete);

            _context.SaveChanges();





            TempData["Success"] =
                "Member deleted successfully!";



            return RedirectToAction(nameof(Index));
        }

    }
}