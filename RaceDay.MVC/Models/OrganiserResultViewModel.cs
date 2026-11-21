
using System.ComponentModel.DataAnnotations;

namespace RaceDay.MVC.Models
{
    // Represents a race result returned by RaceDay.API
    public class OrganiserResultViewModel
    {
        public int Id { get; set; }

        public int EnrolmentId { get; set; }

        public TimeSpan FinishTime { get; set; }

        public int Position { get; set; }

        public int ParticipantId { get; set; }

        public int RaceEventId { get; set; }

        public int RaceCategoryId { get; set; }

        // Display the category name instead of its ID.
        public string CategoryName { get; set; } = "";
    }

    // Used when an Organiser records a new result.
    public class CreateResultViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Select a valid enrolment.")]
        public int EnrolmentId { get; set; }

        [Required(ErrorMessage = "Enter the finishing time.")]
        [Display(Name = "Finish Time (HH:mm:ss)")]
        [RegularExpression(
            @"^\d+:[0-5]\d:[0-5]\d$",
            ErrorMessage =
                "Use the format HH:mm:ss, for example 01:35:20.")]
        public string FinishTime { get; set; } = "";

        [Range(1, int.MaxValue,
            ErrorMessage = "Position must be greater than zero.")]
        public int Position { get; set; }

        public int RaceEventId { get; set; }
    }

    // Displays all results for a selected racing event.
    public class EventResultsViewModel
    {
        public int RaceEventId { get; set; }

        public string EventName { get; set; } = "";

        public List<OrganiserResultViewModel> Results
        { get; set; } = new();

        // Participants who can receive results.
        public List<OrganiserEnrolmentViewModel> Enrolments
        { get; set; } = new();

        public CreateResultViewModel NewResult
        { get; set; } = new();
    }
}
