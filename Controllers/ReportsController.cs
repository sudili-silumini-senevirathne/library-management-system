using LibraryManagementEF.Data;
using LibraryManagementEF.Helpers;
using LibraryManagementEF.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LibraryManagementEF.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;


        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }



        // ==========================
        // REPORT DASHBOARD
        // ==========================

        public IActionResult Index()
        {

            var report = new ReportViewModel();



            // ==========================
            // BOOKS
            // ==========================

            report.TotalBooks =
                _context.Titles.Count();


            report.TotalBookCopies =
                _context.Books.Count();





            // ==========================
            // MEMBERS
            // ==========================

            report.TotalMembers =
                _context.Members.Count();







            // ==========================
            // BORROW RECORDS
            // ==========================

            report.TotalBorrowRecords =
                _context.BorrowRecords.Count();



            report.CurrentlyBorrowed =
                _context.BorrowRecords
                .Count(b => b.ReturnDate == null);



            report.ReturnedBooks =
                _context.BorrowRecords
                .Count(b => b.ReturnDate != null);








            // ==========================
            // MOST BORROWED BOOKS
            // ==========================

            report.MostBorrowedBooks =
                _context.BorrowRecords
                .Select(b => new
                {
                    b.Book.TitleId,
                    b.Book.Title.TitleName,
                    b.Book.Title.Author
                })
                .GroupBy(b => new
                {
                    b.TitleId,
                    b.TitleName,
                    b.Author
                })
                .Select(g => new MostBorrowedBookViewModel
                {
                    BookTitle = g.Key.TitleName ?? string.Empty,
                    Author = g.Key.Author ?? string.Empty,
                    BorrowCount = g.Count()
                })
                .OrderByDescending(x => x.BorrowCount)
                .Take(5)
                .ToList();









            // ==========================
            // TOP MEMBERS
            // ==========================

            report.TopMembers =
                _context.BorrowRecords
                .Where(b => b.MemberId != null && b.Member != null)
                .GroupBy(b => new
                {
                    b.MemberId,
                    b.Member!.Name,
                    b.Member.Email
                })
                .Select(g => new TopMemberViewModel
                {
                    MemberName = g.Key.Name,
                    Email = g.Key.Email,
                    BorrowCount = g.Count()
                })
                .OrderByDescending(x => x.BorrowCount)
                .Take(5)
                .ToList();








            // ==========================
            // FINE DETAILS
            // ==========================

            report.TotalFine =
                _context.BorrowRecords
                .Sum(b => (decimal?)b.Fine) ?? 0;



            report.PaidFine =
                _context.BorrowRecords
                .Where(b => b.IsFinePaid)
                .Sum(b => (decimal?)b.Fine) ?? 0;



            report.PendingFine =
                _context.BorrowRecords
                .Where(b => !b.IsFinePaid)
                .Sum(b => (decimal?)b.Fine) ?? 0;







            // ==========================
            // CATEGORY REPORT
            // ==========================

            var storedCategories = _context.Books
                .AsNoTracking()
                .Select(b => b.Title.Category)
                .ToList();

            report.CategoryCounts =
                BookCategoryCatalog.CreateCounts(storedCategories);



            return View(report);

        }

        // ==========================
        // EXPORT PDF
        // ==========================

        public IActionResult ExportPdf()
        {

            var totalBooks =
                _context.Titles.Count();


            var totalCopies =
                _context.Books.Count();


            var totalMembers =
                _context.Members.Count();


            var borrowed =
                _context.BorrowRecords
                .Count(b => b.ReturnDate == null);


            var returned =
                _context.BorrowRecords
                .Count(b => b.ReturnDate != null);



            var fine =
                _context.BorrowRecords
                .Sum(b => (decimal?)b.Fine) ?? 0;



            var pdf =
            Document.Create(container =>
            {

                container.Page(page =>
                {

                    page.Size(PageSizes.A4);

                    page.Margin(40);



                    page.Header()
                    .AlignCenter()
                    .Text("Library Management System")
                    .FontSize(22)
                    .Bold();




                    page.Content()
                    .Column(column =>
                    {

                        column.Spacing(12);



                        column.Item()
                        .Text(
                        $"Generated Date : {DateTime.Now:dd MMM yyyy}"
                        );



                        column.Item()
                        .Text(
                        $"Total Book Titles : {totalBooks}"
                        );



                        column.Item()
                        .Text(
                        $"Total Book Copies : {totalCopies}"
                        );



                        column.Item()
                        .Text(
                        $"Total Members : {totalMembers}"
                        );



                        column.Item()
                        .Text(
                        $"Currently Borrowed Books : {borrowed}"
                        );



                        column.Item()
                        .Text(
                        $"Returned Books : {returned}"
                        );



                        column.Item()
                        .Text(
                        $"Total Fine : Rs. {fine}"
                        );


                    });



                    page.Footer()
                    .AlignCenter()
                    .Text(
                    "Library Management System Report"
                    );


                });


            })
            .GeneratePdf();



            return File(
                pdf,
                "application/pdf",
                "Library_Report.pdf"
            );

        }







        // ==========================
        // EXPORT EXCEL
        // ==========================

        public IActionResult ExportExcel()
        {

            using (var workbook = new XLWorkbook())
            {


                var sheet =
                workbook.Worksheets.Add("Library Report");



                sheet.Cell(1, 1)
                .Value = "Library Management Report";


                sheet.Cell(1, 1)
                .Style
                .Font
                .Bold = true;




                sheet.Cell(3, 1)
                .Value = "Report Item";


                sheet.Cell(3, 2)
                .Value = "Value";




                sheet.Cell(4, 1)
                .Value = "Total Book Titles";


                sheet.Cell(4, 2)
                .Value =
                _context.Titles.Count();




                sheet.Cell(5, 1)
                .Value = "Total Copies";


                sheet.Cell(5, 2)
                .Value =
                _context.Books.Count();




                sheet.Cell(6, 1)
                .Value = "Total Members";


                sheet.Cell(6, 2)
                .Value =
                _context.Members.Count();




                sheet.Cell(7, 1)
                .Value = "Currently Borrowed";


                sheet.Cell(7, 2)
                .Value =
                _context.BorrowRecords
                .Count(b => b.ReturnDate == null);




                sheet.Cell(8, 1)
                .Value = "Returned Books";


                sheet.Cell(8, 2)
                .Value =
                _context.BorrowRecords
                .Count(b => b.ReturnDate != null);




                sheet.Cell(9, 1)
                .Value = "Total Fine";


                sheet.Cell(9, 2)
                .Value =
                _context.BorrowRecords
                .Sum(b => (decimal?)b.Fine) ?? 0;







                // CATEGORY SHEET

                var categorySheet =
                workbook.Worksheets.Add("Categories");



                categorySheet.Cell(1, 1)
                .Value = "Category";


                categorySheet.Cell(1, 2)
                .Value = "Books Count";



                var storedCategories = _context.Books
                    .AsNoTracking()
                    .Select(b => b.Title.Category)
                    .ToList();

                var categories =
                    BookCategoryCatalog.CreateCounts(storedCategories);



                int row = 2;



                foreach (var category in categories)
                {

                    categorySheet.Cell(row, 1)
                    .Value = category.Key;


                    categorySheet.Cell(row, 2)
                    .Value = category.Value;


                    row++;

                }



                sheet.Columns()
                .AdjustToContents();


                categorySheet.Columns()
                .AdjustToContents();




                using (var stream = new MemoryStream())
                {

                    workbook.SaveAs(stream);



                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        "Library_Report.xlsx"
                    );

                }

            }

        }

    }
}