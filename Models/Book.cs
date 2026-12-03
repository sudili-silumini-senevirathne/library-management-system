using System.ComponentModel.DataAnnotations;

namespace LibraryManagementEF.Models
{
    public class Book
    {
        // Primary Key
        // Represents one physical copy
        public int BookId { get; set; }


        // Foreign Key
        // Links physical copy to book title information
        [Required(ErrorMessage = "Please select a book title")]
        public int TitleId { get; set; }



        // Borrow availability
        public bool IsAvailable { get; set; } = true;



        // Shelf Foreign Key
        [Required(ErrorMessage = "Please select a shelf.")]
        public int? ShelfId { get; set; }
        // Navigation Property
        public Shelf Shelf { get; set; } = null!;



        // Navigation property
        public Title Title { get; set; } = null!;



        // Borrow history
        public ICollection<BorrowRecord> BorrowRecords { get; set; }
            = new List<BorrowRecord>();
    }
}