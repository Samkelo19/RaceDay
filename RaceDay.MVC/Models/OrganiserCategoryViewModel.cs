
using System.ComponentModel.DataAnnotations;

namespace RaceDay.MVC.Models
{
    // Represents a race category returned by RaceDay.API
    public class OrganiserCategoryViewModel
    {
        public int Id { get; set; }

        public int RaceEventId { get; set; }

        [Required(ErrorMessage = "Enter a category name.")]
        [Display(Name = "Category Name")]
        public string Name { get; set; } = "";
    }

    // Used when creating or editing a race category
    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue)]
        public int RaceEventId { get; set; }

        [Required(ErrorMessage = "Enter a category name.")]
        [StringLength(100)]
        [Display(Name = "Category Name")]
        public string Name { get; set; } = "";
    }

    // Used to display an event and its categories
    public class EventCategoriesViewModel
    {
        public int RaceEventId { get; set; }

        public string EventName { get; set; } = "";

        public List<OrganiserCategoryViewModel> Categories
        { get; set; } = new();

        public CategoryFormViewModel NewCategory
        { get; set; } = new();
    }
}
