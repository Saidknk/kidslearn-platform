using System.ComponentModel.DataAnnotations;

namespace KidsLearnMVC.Models.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "First name is required")]
        [StringLength(100)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        [StringLength(100)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; }

        [EmailAddress(ErrorMessage = "Invalid email address")]
        [StringLength(190)]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [StringLength(100)]
        [Display(Name = "Username (for children)")]
        public string Username { get; set; }

        [StringLength(100)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [StringLength(100)]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; }

        [StringLength(20)]
        [Display(Name = "PIN (for children, 4 digits)")]
        public string PIN { get; set; }

        [StringLength(20)]
        [Display(Name = "Confirm PIN")]
        [Compare("PIN", ErrorMessage = "PINs do not match")]
        public string ConfirmPIN { get; set; }

        [Required(ErrorMessage = "Please select account type")]
        [StringLength(20)]
        [Display(Name = "Account Type")]
        public string UserType { get; set; } // child, parent, admin

        [Range(5, 12, ErrorMessage = "Age must be between 5 and 12")]
        [Display(Name = "Age (for children)")]
        public byte? Age { get; set; }

        [EmailAddress]
        [StringLength(190)]
        [Display(Name = "Parent Email (for children)")]
        public string ParentEmail { get; set; }

        [StringLength(50)]
        [Display(Name = "Admin Code (for admin accounts)")]
        public string AdminCode { get; set; }
    }
}

