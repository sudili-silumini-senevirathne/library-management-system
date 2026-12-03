using System.ComponentModel.DataAnnotations;

namespace LibraryManagementEF.Models
{
    public class Shelf
    {
        public int ShelfId { get; set; }

        [Required]
        [StringLength(20)]
        public string ShelfCode { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Description { get; set; }

        [Range(1, 1000)]
        public int Capacity { get; set; }

        // Navigation Property
        public ICollection<Book> Books { get; set; }
            = new List<Book>();
    }
}