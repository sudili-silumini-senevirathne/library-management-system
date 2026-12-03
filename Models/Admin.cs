using System.ComponentModel.DataAnnotations;

namespace LibraryManagementEF.Models
{
    public class Admin
    {
        [Required]
        public string Email { get; set; }


        [Required]
        public string Password { get; set; }


        public bool RememberMe { get; set; }
    }
}