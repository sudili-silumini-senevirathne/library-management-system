using System.Collections.Generic;

namespace LibraryManagementEF.Models
{
    public class ReportViewModel
    {
        // ==========================
        // BOOK REPORT
        // ==========================

        public int TotalBooks { get; set; }

        public int TotalBookCopies { get; set; }



        // ==========================
        // MEMBER REPORT
        // ==========================

        public int TotalMembers { get; set; }



        // ==========================
        // BORROW REPORT
        // ==========================

        public int TotalBorrowRecords { get; set; }

        public int CurrentlyBorrowed { get; set; }

        public int ReturnedBooks { get; set; }



        // ==========================
        // FINE REPORT
        // ==========================

        public decimal TotalFine { get; set; }

        public decimal PaidFine { get; set; }

        public decimal PendingFine { get; set; }



        // ==========================
        // CATEGORY REPORT
        // ==========================

        public Dictionary<string, int> CategoryCounts { get; set; } = new();




        // ==========================
        // MOST BORROWED BOOKS
        // ==========================

        public List<MostBorrowedBookViewModel> MostBorrowedBooks { get; set; } = new();




        // ==========================
        // TOP MEMBERS
        // ==========================

        public List<TopMemberViewModel> TopMembers { get; set; } = new();

    }





    // ==================================
    // MOST BORROWED BOOK MODEL
    // ==================================

    public class MostBorrowedBookViewModel
    {

        public string BookTitle { get; set; } = string.Empty;

        public string Author { get; set; } = string.Empty;

        public int BorrowCount { get; set; }

    }





    // ==================================
    // TOP MEMBER MODEL
    // ==================================

    public class TopMemberViewModel
    {

        public string MemberName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public int BorrowCount { get; set; }

    }

}