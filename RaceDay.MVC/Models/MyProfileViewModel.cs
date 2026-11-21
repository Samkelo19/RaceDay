
namespace RaceDay.MVC.Models
{
    // Stores profile information received
    // from RaceDay.API.
    public class MyProfileViewModel
    {
        // Unique ID of the logged-in user
        public int Id { get; set; }

        // Participant's full name
        public string FullName { get; set; } = "";

        // Participant's email address
        public string Email { get; set; } = "";

        // User's role: Participant or Organiser
        public string Role { get; set; } = "";
    }
}
