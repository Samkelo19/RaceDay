
namespace RaceDay.API.Models
{
    public class RaceEvent
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public DateTime EventDate { get; set; }

        public string Location { get; set; } = "";

        public decimal DistanceKm { get; set; }

        public string EventType { get; set; } = "";

        public int OrganiserId { get; set; }
    }
}
