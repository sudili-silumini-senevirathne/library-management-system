using System.ComponentModel.DataAnnotations;

namespace LibraryManagementEF.Models
{
    public class BorrowRecord
    {
        // Primary Key
        public int BorrowRecordId { get; set; }



        // ===============================
        // Physical Book Copy
        // ===============================

        [Required(ErrorMessage = "Please select a book copy.")]
        public int BookId { get; set; }




        // ===============================
        // Member
        // ===============================

        // Admin can select member
        // Normal users are assigned automatically
        public int? MemberId { get; set; }




        // ===============================
        // Borrow Dates
        // ===============================

        [Required]
        public DateTime BorrowDate { get; set; }
            = DateTime.Now;



        [Required]
        public DateTime DueDate { get; set; }
            = DateTime.Now.AddDays(14);




        // ===============================
        // Return Information
        // ===============================

        public DateTime? ReturnDate { get; set; }





        // ===============================
        // Fine Management
        // ===============================

        [Range(0, double.MaxValue)]
        public decimal Fine { get; set; }
            = 0;



        public bool IsFinePaid { get; set; }
            = false;




        // ===============================
        // Navigation Properties
        // ===============================


        // One physical copy
        // can have many borrow records
        public Book Book { get; set; }
            = null!;



        // Member who borrowed
        public Member? Member { get; set; }

    }
}