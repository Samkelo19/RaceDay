
namespace RaceDay.MVC.Models
{
    // Displays a Participant's registered races
    public class MyEnrolmentViewModel
    {
        public int Id { get; set; }

        public int RaceEventId { get; set; }

        public int RaceCategoryId { get; set; }

        public int ParticipantId { get; set; }

        public DateTime EnrolledAt { get; set; }

        // Additional details loaded from RaceDay.API
        public string EventName { get; set; } = "";

        public DateTime EventDate { get; set; }

        public string Location { get; set; } = "";

        public string CategoryName { get; set; } = "";
    }
}
