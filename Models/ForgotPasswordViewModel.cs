using System.ComponentModel.DataAnnotations;

namespace LibraryManagementEF.Models
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid real-world email address.")]
        public string Email { get; set; } = string.Empty;
    }
}