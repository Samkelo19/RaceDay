
namespace RaceDay.API.Models
{
    public class RaceResult
    {
        public int Id { get; set; }

        public int EnrolmentId { get; set; }

        public TimeSpan FinishTime { get; set; }

        public int Position { get; set; }
    }
}
