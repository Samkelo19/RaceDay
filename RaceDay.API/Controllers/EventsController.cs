
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RaceDay.API.Data;
using RaceDay.API.Models;
using System.Security.Claims;

namespace RaceDay.API.Controllers
{
    [ApiController]
    [Route("api/events")]
    [Authorize]
    public class EventsController : ControllerBase
    {
        private readonly RaceDayDbContext _db;

        public EventsController(RaceDayDbContext db)
        {
            _db = db;
        }

        // GET: api/events
        // Both roles can view all events.
        [HttpGet]
        public async Task<IActionResult> GetEvents()
        {
            var events = await _db.Events
                .AsNoTracking()
                .ToListAsync();

            return Ok(events);
        }

        // GET: api/events/1
        // Both roles can view one event.
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetEvent(int id)
        {
            var raceEvent = await _db.Events
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);

            if (raceEvent == null)
                return NotFound("Event not found.");

            return Ok(raceEvent);
        }

        // POST: api/events
        // Only Organisers can create events.
        [HttpPost]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> CreateEvent(
            [FromBody] EventRequestDto request)
        {
            if (!IsValid(request))
                return BadRequest(
                    "Enter valid event details.");

            if (!TryGetUserId(out int organiserId))
                return Unauthorized();

            var raceEvent = new RaceEvent
            {
                Name = request.Name.Trim(),
                Description = request.Description.Trim(),
                EventDate = request.EventDate,
                Location = request.Location.Trim(),
                DistanceKm = request.DistanceKm,
                EventType = request.EventType.Trim(),
                OrganiserId = organiserId
            };

            _db.Events.Add(raceEvent);
            await _db.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetEvent),
                new { id = raceEvent.Id },
                raceEvent);
        }

        // PUT: api/events/1
        // Only the event's Organiser can edit it.
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> UpdateEvent(
            int id, [FromBody] EventRequestDto request)
        {
            if (!TryGetUserId(out int organiserId))
                return Unauthorized();

            var raceEvent = await _db.Events
                .FirstOrDefaultAsync(e => e.Id == id);

            if (raceEvent == null)
                return NotFound("Event not found.");

            if (raceEvent.OrganiserId != organiserId)
                return Forbid();

            if (!IsValid(request))
                return BadRequest(
                    "Enter valid event details.");

            raceEvent.Name = request.Name.Trim();
            raceEvent.Description =
                request.Description.Trim();
            raceEvent.EventDate = request.EventDate;
            raceEvent.Location = request.Location.Trim();
            raceEvent.DistanceKm = request.DistanceKm;
            raceEvent.EventType = request.EventType.Trim();

            await _db.SaveChangesAsync();

            return Ok(raceEvent);
        }

        // DELETE: api/events/1
        // Only the event's Organiser can delete it.
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Organiser")]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            if (!TryGetUserId(out int organiserId))
                return Unauthorized();

            var raceEvent = await _db.Events
                .FirstOrDefaultAsync(e => e.Id == id);

            if (raceEvent == null)
                return NotFound("Event not found.");

            if (raceEvent.OrganiserId != organiserId)
                return Forbid();

            _db.Events.Remove(raceEvent);
            await _db.SaveChangesAsync();

            return Ok(new
            {
                message = "Event deleted successfully"
            });
        }

        // Read the logged-in user's ID.
        private bool TryGetUserId(out int userId)
        {
            return int.TryParse(
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier),
                out userId);
        }

        // Check that the event details are valid.
        private static bool IsValid(EventRequestDto dto)
        {
            return !string.IsNullOrWhiteSpace(dto.Name)
                && !string.IsNullOrWhiteSpace(dto.Location)
                && dto.DistanceKm > 0
                && dto.EventDate > DateTime.Now
                && new[] { "Run", "Walk", "Cycle" }
                    .Contains(dto.EventType);
        }
    }

    public class EventRequestDto
    {
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime EventDate { get; set; }
        public string Location { get; set; } = "";
        public decimal DistanceKm { get; set; }
        public string EventType { get; set; } = "";
    }
}
