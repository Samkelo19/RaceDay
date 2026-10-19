
namespace RaceDay.API.Models
{
    public class RaceCategory
    {
        public int Id { get; set; }

        public int RaceEventId { get; set; }

        public string Name { get; set; } = "";
    }
}
