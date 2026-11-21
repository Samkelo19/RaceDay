
namespace RaceDay.MVC.Models
{
    // Information displayed on the Event Details page
    public class EventDetailsViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public DateTime EventDate { get; set; }

        public string Location { get; set; } = "";

        public decimal DistanceKm { get; set; }

        public string EventType { get; set; } = "";

        // Categories available for this event
        public List<RaceCategoryViewModel> Categories
        { get; set; } = new();

        // Category selected by the Participant
        public int SelectedCategoryId { get; set; }
    }

    // Represents a category returned by RaceDay.API
    public class RaceCategoryViewModel
    {
        public int Id { get; set; }

        public int RaceEventId { get; set; }

        public string Name { get; set; } = "";
    }
}
