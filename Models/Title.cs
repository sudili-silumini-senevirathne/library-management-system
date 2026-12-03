using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LibraryManagementEF.Models
{
    public class Title
    {
        // Primary Key
        public int TitleId { get; set; }



        // ISBN
        [Required(ErrorMessage = "ISBN is required")]
        [StringLength(20, ErrorMessage = "ISBN cannot exceed 20 characters")]
        public string? ISBN { get; set; } 



        // Book title name
        [Required(ErrorMessage = "Book title is required")]
        [StringLength(100, ErrorMessage = "Title cannot exceed 100 characters")]
        public string? TitleName { get; set; }


        // Author
        [Required(ErrorMessage = "Author name is required")]
        [StringLength(100, ErrorMessage = "Author name cannot exceed 100 characters")]
        public string? Author { get; set; }


        // Category
        [Required(ErrorMessage = "Category is required")]
        [StringLength(50, ErrorMessage = "Category cannot exceed 50 characters")]
        public string? Category { get; set; }


        // Cover image can be either a local filename or an absolute URL
        // returned by Smart Book Search / Open Library.
        public string? CoverImage { get; set; }

        [NotMapped]
        public string? CoverUrl
        {
            get
            {
                if (string.IsNullOrWhiteSpace(CoverImage))
                    return null;

                var value = CoverImage.Trim();

                if (Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    return uri.ToString();
                }

                return "/images/books/" + Uri.EscapeDataString(value);
            }
        }



        // Navigation property
        // One title can have multiple physical copies
        public ICollection<Book> Books { get; set; }
            = new List<Book>();
    }
}