
using System.ComponentModel.DataAnnotations;

namespace RaceDay.MVC.Models
{
    // Model used to edit an existing racing event
    public class EditEventViewModel
    {
        // ID of the event being edited
        public int Id { get; set; }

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
