
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Data;
using RaceDay.API.Models;
using System.Security.Claims;

namespace RaceDay.API.Controllers
{
    [ApiController]
    [Route("api/categories")]
    [Authorize]
    public class CategoriesController : ControllerBase
    {
        private readonly RaceDayDbContext _db;

        public CategoriesController(RaceDayDbContext db)
        {
            _db = db;
        }

        // View all categories for an event
        [HttpGet("event/{eventId:int}")]
        public async Task<IActionResult> GetCategories(int eventId)
        {
            var eventExists = await _db.Events
                .AnyAsync(e => e.Id == eventId);

            if (!eventExists)
                return NotFound("Event not found.");

            var categories = await _db.Categories
                .Where(c => c.RaceEventId == eventId)
                .ToListAsync();

            return Ok(categories);
        }

        // View one category
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetCategory(int id)
        {
            var category = await _db.Categories.FindAsync(id);

            if (category == null)
                return NotFound("Category not found.");

            return Ok(category);
        }

        // Organisers create categories for their own events
        [HttpPost]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> Create(CategoryRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("Category name is required.");

            var raceEvent = await _db.Events
                .FindAsync(dto.RaceEventId);

            if (raceEvent == null)
                return NotFound("Event not found.");

            if (!IsOwner(raceEvent))
                return Forbid();

            var name = dto.Name.Trim();

            bool exists = await _db.Categories.AnyAsync(c =>
                c.RaceEventId == dto.RaceEventId &&
                c.Name == name);

            if (exists)
                return Conflict("Category already exists.");

            var category = new RaceCategory
            {
                RaceEventId = dto.RaceEventId,
                Name = name
            };

            _db.Categories.Add(category);
            await _db.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCategory),
                new { id = category.Id },
                category);
        }

        // Organisers edit categories for their own events
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> Update(
            int id, CategoryRequestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("Category name is required.");

            var category = await _db.Categories.FindAsync(id);

            if (category == null)
                return NotFound("Category not found.");

            var raceEvent = await _db.Events
                .FindAsync(category.RaceEventId);

            if (raceEvent == null)
                return NotFound("Event not found.");

            if (!IsOwner(raceEvent))
                return Forbid();

            if (dto.RaceEventId != category.RaceEventId)
                return BadRequest(
                    "Cannot move a category to another event.");

            var name = dto.Name.Trim();

            bool exists = await _db.Categories.AnyAsync(c =>
                c.Id != id &&
                c.RaceEventId == category.RaceEventId &&
                c.Name == name);

            if (exists)
                return Conflict("Category already exists.");

            category.Name = name;

            await _db.SaveChangesAsync();

            return Ok(category);
        }

        // Organisers delete categories for their own events
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _db.Categories.FindAsync(id);

            if (category == null)
                return NotFound("Category not found.");

            var raceEvent = await _db.Events
                .FindAsync(category.RaceEventId);

            if (raceEvent == null)
                return NotFound("Event not found.");

            if (!IsOwner(raceEvent))
                return Forbid();

            bool hasEnrolments = await _db.Enrolments
                .AnyAsync(e => e.RaceCategoryId == id);

            if (hasEnrolments)
                return Conflict(
                    "Cannot delete a category with enrolments.");

            _db.Categories.Remove(category);
            await _db.SaveChangesAsync();

            return NoContent();
        }

        private bool IsOwner(RaceEvent raceEvent)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(userId, out int id)
                && raceEvent.OrganiserId == id;
        }
    }

    public class CategoryRequestDto
    {
        public int RaceEventId { get; set; }
        public string Name { get; set; } = "";
    }
}
  