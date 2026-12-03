using System.ComponentModel.DataAnnotations;

namespace LibraryManagementEF.Models
{
    public class Member
    {
        public int MemberId { get; set; }



        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;



        [Required]
        [Phone]
        public string Phone { get; set; } = string.Empty;



        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;



        // Link with Identity User
        public string? UserId { get; set; }


        public ApplicationUser? User { get; set; }



        // Borrow history
        public ICollection<BorrowRecord> BorrowRecords { get; set; }
            = new List<BorrowRecord>();
    }
}