
namespace RaceDay.API.Models
{
    public class Enrolment
    {
        public int Id { get; set; }

        public int ParticipantId { get; set; }

        public int RaceEventId { get; set; }

        public int RaceCategoryId { get; set; }

        public DateTime EnrolledAt { get; set; }
            = DateTime.UtcNow;
    }
}
