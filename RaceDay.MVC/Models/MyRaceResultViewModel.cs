
using System;

namespace RaceDay.MVC.Models
{
    // Represents a Participant's race result
    // returned by RaceDay.API.
    public class MyRaceResultViewModel
    {
        public int Id { get; set; }

        public int EnrolmentId { get; set; }

        public int ParticipantId { get; set; }

        public int RaceEventId { get; set; }

        public int RaceCategoryId { get; set; }

        public TimeSpan FinishTime { get; set; }

        public int Position { get; set; }

        // These details will be retrieved
        // from the event and category endpoints.
        public string EventName { get; set; } = "";

        public DateTime EventDate { get; set; }

        public string CategoryName { get; set; } = "";
    }
}
