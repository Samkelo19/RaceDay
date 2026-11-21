
namespace RaceDay.MVC.Models
{
    // Represents an enrolment returned by RaceDay.API
    public class OrganiserEnrolmentViewModel
    {
        public int Id { get; set; }

        public int ParticipantId { get; set; }

        public int RaceEventId { get; set; }

        public int RaceCategoryId { get; set; }

        public DateTime EnrolledAt { get; set; }

        // Category name to display on the MVC page
        public string CategoryName { get; set; } = "";
    }

    // Represents the Organiser's enrolment page
    public class EventEnrolmentsViewModel
    {
        public int RaceEventId { get; set; }

        public string EventName { get; set; } = "";

        public List<OrganiserEnrolmentViewModel> Enrolments
        { get; set; } = new();
    }
}
