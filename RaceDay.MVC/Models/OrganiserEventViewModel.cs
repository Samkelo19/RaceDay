
namespace RaceDay.MVC.Models
{
    // Event information received from RaceDay.API
    public class OrganiserEventViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public DateTime EventDate { get; set; }

        public string Location { get; set; } = "";

        public decimal DistanceKm { get; set; }

        public string EventType { get; set; } = "";

        public int OrganiserId { get; set; }

        // URL of the event banner saved in Azure Blob Storage.
        public string? BannerImageUrl { get; set; }
    }
}
