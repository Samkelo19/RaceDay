
using System.ComponentModel.DataAnnotations;

namespace RaceDay.MVC.Models
{
    // Information entered when creating a race
    public class CreateEventViewModel
    {
        [Required(ErrorMessage = "Enter an event name.")]
        [StringLength(150)]
        [Display(Name = "Event Name")]
        public string Name { get; set; } = "";

        [Display(Name = "Description")]
        public string Description { get; set; } = "";

        [Required(ErrorMessage = "Select an event date.")]
        [Display(Name = "Event Date")]
        public DateTime EventDate { get; set; }

        [Required(ErrorMessage = "Enter a location.")]
        [Display(Name = "Location")]
        public string Location { get; set; } = "";

        [Range(
            0.01,
            10000,
            ErrorMessage = "Distance must be greater than zero.")]
        [Display(Name = "Distance (km)")]
        public decimal DistanceKm { get; set; }

        [Required(ErrorMessage = "Select an event type.")]
        [Display(Name = "Event Type")]
        public string EventType { get; set; } = "";
    }
}
