
using System.ComponentModel.DataAnnotations;

namespace RaceDay.MVC.Models
{
    // Stores information entered when a Participant edits their profile.
    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(254)]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = "";
    }
}
